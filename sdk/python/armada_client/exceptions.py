"""
What a call raises. Everything is an ArmadaError:

    ArmadaError
        ArmadaApiError               the Admiral answered with an error
            AuthenticationError      401: no credential, or one that is not valid (any more)
            ElevationRequiredError   the act needs the password again (elevate, then retry)
            ContractMismatchError    client and Admiral speak different contracts
        UnexpectedAnswerError        a success answer that this package cannot read
        ArmadaConnectionError        no answer arrived
            ArmadaTimeoutError       no answer arrived in time
"""

import json
from collections.abc import Mapping
from typing import Any

from .contract import CONTRACT_MISMATCH_CODE, CONTRACT_VERSION, ContractProblem, Side, problem_of_refusal
from .models.api_error_category import ApiErrorCategory
from .models.error_code import ErrorCode


class ArmadaError(Exception):
    """The base of everything this package raises on its own."""


class ArmadaConnectionError(ArmadaError):
    """No answer arrived. __cause__ is the original error. The request may have reached the Admiral."""


class ArmadaTimeoutError(ArmadaConnectionError):
    """No answer arrived in time."""


class UnexpectedAnswerError(ArmadaError):
    """The answer says success, and its status or its body is not what this package knows for the call."""

    def __init__(self, status: int, content: bytes):
        super().__init__(f"The answer with status {status} is not one this client can read.")
        self.status = status
        self.content = content


class ArmadaApiError(ArmadaError):
    """The Admiral answered with an error. The text of the exception is the Admiral's message."""

    def __init__(
        self,
        message: str,
        status: int,
        *,
        category: str | None = None,
        data: Mapping[str, Any] | None = None,
        body: Any = None,
        retry_after: float | None = None,
    ):
        super().__init__(message)
        self.message = message
        """The Admiral's message, for a person. Not stable: do not parse it."""

        self.status = status
        """The HTTP status, or 0 when no request was sent."""

        self.category = ApiErrorCategory(category) if category else None
        """What kind of error it is. It always agrees with the status."""

        self.data = dict(data or {})
        """Structured detail. Which fields it has depends on the code."""

        code = self.data.get("Code")
        self.code = ErrorCode(code) if isinstance(code, str) and code else None
        """
        The exact reason, when it has a registered code: compare it with a member of ErrorCode. A code that is newer than
        this package is a value without a member, and compares equal to its text.
        """

        self.body = body
        """The whole body as it arrived: parsed JSON, or text."""

        self.retry_after = retry_after
        """Seconds to wait before another try, when the Admiral said so."""


class AuthenticationError(ArmadaApiError):
    """No credential was sent, or it is not valid. Sign in again."""


class ElevationRequiredError(ArmadaApiError):
    """The act needs fresh proof that the person is present: call ArmadaClient.elevate with the password and retry."""


class ContractMismatchError(ArmadaApiError):
    """
    The Admiral speaks another contract major than this package: found before the first call (status 0), or by an Admiral
    that refused the request (its status).
    """

    def __init__(self, problem: ContractProblem, status: int = 0, **details: Any):
        details.setdefault("data", {"Code": CONTRACT_MISMATCH_CODE})
        super().__init__(problem.message, status, **details)
        self.side: Side = problem.side
        """What to update: "admiral", "client" or "unknown"."""

        self.client_contract = CONTRACT_VERSION
        """The contract of this package."""

        self.server_contract = problem.server_contract
        """The contract the Admiral reported, or None when it reported none or it is not known."""

        self.server_version = problem.server_version
        """The Admiral's product version, or None when it is not known."""


def error_of(
    status: int, content: bytes, retry_after: str | None = None, *, default: str | None = None
) -> ArmadaApiError:
    """The error for a status from 400 on and its body."""
    text = content.decode("utf-8", "replace")
    try:
        body = json.loads(text)
    except ValueError:
        body = text
    fields: Mapping[str, Any] = body if isinstance(body, Mapping) else {}
    message = fields.get("Message") or fields.get("Description") or default or f"{status}: {text}"
    category = fields.get("Error")
    data = fields.get("Data")
    return build_error(
        str(message),
        status,
        category=category if isinstance(category, str) else None,
        data=data if isinstance(data, Mapping) else None,
        body=body,
        retry_after=float(retry_after) if retry_after and retry_after.isdigit() else None,
    )


def build_error(message: str, status: int, *, data: Mapping[str, Any] | None, **details: Any) -> ArmadaApiError:
    """The error of the class that fits the status and the code."""
    if data is not None and data.get("Code") == CONTRACT_MISMATCH_CODE:
        return ContractMismatchError(problem_of_refusal(message, data), status, data=data, **details)
    if data is not None and data.get("Code") == "ElevationRequired":
        return ElevationRequiredError(message, status, data=data, **details)
    kind = AuthenticationError if status == 401 else ArmadaApiError
    return kind(message, status, data=data, **details)
