"""
The contract this package speaks. The Admiral reports its own as ContractVersion (major.minor) on
GET /api/v1/status/health, and the client sends this one in the X-Armada-Contract header of every request. Two sides work
together when their major versions are equal. No request is made here: client.py checks before the first call.
"""

import re
from collections.abc import Mapping
from dataclasses import dataclass
from typing import Any, Literal, TypeGuard

CONTRACT_VERSION = "2.0"
"""The contract version (major.minor) of this package. Equal to Constants.ContractVersion of the Admiral it ships with."""

CONTRACT_MAJOR = int(CONTRACT_VERSION.split(".")[0])
"""The contract major an Admiral has to report."""

CONTRACT_HEADER = "X-Armada-Contract"
"""The request header that carries the contract version."""

CONTRACT_MISMATCH_CODE = "ContractMismatch"
"""The error code of an Admiral that refuses this contract, and of the error the client raises itself."""

Side = Literal["admiral", "client", "unknown"]
"""Which side has to be updated. "unknown" when the Admiral refused, or reported a version that cannot be read."""


@dataclass(frozen=True)
class ContractProblem:
    """What differs between the two sides, and what to do about it."""

    side: Side
    """The side to update."""

    message: str
    """A sentence for a person, naming the side to update."""

    server_contract: str | None
    """The contract the Admiral reported, or None when it reported none (1.3.0 and earlier) or it is not known."""

    server_version: str | None
    """The Admiral's product version, or None when it is not known."""


def compare_contract(server_contract: str | None, server_version: str | None = None) -> ContractProblem | None:
    """
    Compare what an Admiral reports with this package. None when they work together. An Admiral that reports no contract is
    from before contracts were numbered, which makes it contract 1.
    """
    reported = (server_contract or "").strip()
    product = f" {server_version}" if server_version else ""
    version = server_version or None
    if reported and not re.match(r"[0-9]+(\.|$)", reported):
        message = (
            f'The Armada Admiral{product} reported a contract version that cannot be read ("{reported}"). '
            f"This client needs contract {CONTRACT_MAJOR}.x."
        )
        return ContractProblem("unknown", message, reported, version)
    major = int(reported.split(".")[0]) if reported else 1
    if major == CONTRACT_MAJOR:
        return None
    spoken = f"contract {reported}" if reported else "contract 1"
    if major < CONTRACT_MAJOR:
        message = (
            f"The Armada Admiral{product} is too old for this client: it speaks {spoken} and this client needs "
            f"{CONTRACT_MAJOR}.x. Update the Admiral."
        )
        return ContractProblem("admiral", message, reported or None, version)
    message = (
        f"This client is too old for the Armada Admiral{product}: the Admiral speaks {spoken} and this client speaks "
        f"{CONTRACT_VERSION}. Update this client."
    )
    return ContractProblem("client", message, reported, version)


def is_health(health: object) -> TypeGuard[Mapping[str, Any]]:
    """Whether a body is an Admiral's health. Anything else says nothing about the contract."""
    return isinstance(health, Mapping) and (
        isinstance(health.get("ContractVersion"), str) or isinstance(health.get("Status"), str)
    )


def problem_of_health(health: Mapping[str, Any]) -> ContractProblem | None:
    """The problem a health body reports, or None when the two sides work together."""
    contract, version = health.get("ContractVersion"), health.get("Version")
    return compare_contract(
        contract if isinstance(contract, str) else None, version if isinstance(version, str) else None
    )


def problem_of_refusal(message: str, data: Mapping[str, Any]) -> ContractProblem:
    """The problem behind an Admiral's refusal, with the Admiral's own message."""
    contract = data.get("AdmiralContract")
    compared = compare_contract(contract) if isinstance(contract, str) else None
    return ContractProblem(compared.side if compared else "unknown", message, contract or None, None)
