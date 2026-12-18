"""The connection to one Admiral, which every generated call takes as its client argument."""

import asyncio
import ssl
import threading
from collections.abc import Callable, Mapping
from types import TracebackType
from typing import Any, Self, TypeVar

import httpx2

from .contract import CONTRACT_HEADER, CONTRACT_VERSION, is_health, problem_of_health
from .exceptions import (
    ArmadaConnectionError,
    ArmadaTimeoutError,
    AuthenticationError,
    ContractMismatchError,
    UnexpectedAnswerError,
    error_of,
)
from .models.authenticate_request import AuthenticateRequest
from .models.authenticate_result import AuthenticateResult
from .wire import query_text

T = TypeVar("T")

HEALTH_PATH = "/api/v1/status/health"
AUTHENTICATE_PATH = "/api/v1/authenticate"
ELEVATE_PATH = "/api/v1/account/elevate"
ELEVATION_HEADER = "X-Armada-Elevation"
CONTRACT_CHECK_TIMEOUT = 10.0
DEFAULT_TIMEOUT = 30.0


class ArmadaClient:
    """
    One Admiral, one credential. Sign in with a password (sign_in), or pass a personal token. Use it for
    plain calls (get_vessels.sync(client=client)), asynchronous ones (await get_vessels.asyncio(client=client)) or both.
    It may be shared by threads; its asynchronous side belongs to one event loop.

    Close it, or use it as a context manager ("with", or "async with" once asynchronous calls were made).
    """

    def __init__(
        self,
        base_url: str,
        *,
        token: str | None = None,
        timeout: float | None = DEFAULT_TIMEOUT,
        verify: bool | ssl.SSLContext = True,
        headers: Mapping[str, str] | None = None,
        check_contract: bool = True,
        transport: httpx2.BaseTransport | None = None,
        async_transport: httpx2.AsyncBaseTransport | None = None,
    ):
        """
        :param base_url: Where the Admiral is, for example http://localhost:7890. A path prefix is kept.
        :param token: A personal token (armada token create).
        :param timeout: Seconds a call may take, or None for no limit.
        :param verify: False to accept any TLS certificate, or an SSL context of your own.
        :param headers: Headers for every request, for a proxy in between. They never replace the client's own.
        :param check_contract: Whether to read the Admiral's contract before the first call. The header is sent either way.
        :param transport: Replaces the connection of plain calls, for tests.
        :param async_transport: Replaces the connection of asynchronous calls, for tests.
        """
        if not base_url.lower().startswith(("http://", "https://")):
            raise ValueError("base_url must start with http:// or https://")
        self.base_url = base_url.rstrip("/")
        self.timeout = timeout
        self.verify = verify
        self._bearer = token
        self._session_token: str | None = None
        self._elevation: str | None = None
        self._extra_headers = dict(headers or {})
        self._check_contract = check_contract
        self._contract_confirmed = False
        self._contract_lock = threading.Lock()
        self._contract_lock_async = asyncio.Lock()
        self._transport = transport
        self._async_transport = async_transport
        self._open_lock = threading.Lock()
        self._http: httpx2.Client | None = None
        self._async_http: httpx2.AsyncClient | None = None

    # Signing in

    @property
    def session_token(self) -> str | None:
        """The session token from signing in. Set it to continue a session you kept, or to None to forget it."""
        return self._session_token

    @session_token.setter
    def session_token(self, token: str | None) -> None:
        self._session_token = token
        self._elevation = None

    def sign_in(self, email: str, password: str, tenant_id: str = "default") -> AuthenticateResult:
        """
        Sign in and use the session for every call that follows. The answer says when the session ends (expires_utc) and
        whether the Admiral wants a new password before it lets this user do anything else (password_change_required).

        :raises AuthenticationError: The email, the password or the tenant is wrong.
        :raises ArmadaApiError: The account cannot sign in (403), or there were too many attempts (429).
        """
        body = AuthenticateRequest(email=email, password=password, tenant_id=tenant_id)
        return self._signed_in(self._send(self._sign_in_call(body), signing_in=True))

    async def sign_in_async(self, email: str, password: str, tenant_id: str = "default") -> AuthenticateResult:
        """The asynchronous form of sign_in."""
        body = AuthenticateRequest(email=email, password=password, tenant_id=tenant_id)
        return self._signed_in(await self._send_async(self._sign_in_call(body), signing_in=True))

    def elevate(self, password: str) -> None:
        """
        Prove that the person of the session is present, for an act that asks for it (the error code ElevationRequired),
        such as creating a token. It is kept in memory only, and ends some minutes after its last use.

        :raises ArmadaApiError: The password is wrong, or the client has a token and no session (403).
        """
        self._elevated(self._send(self._elevate_call(password)))

    async def elevate_async(self, password: str) -> None:
        """The asynchronous form of elevate."""
        self._elevated(await self._send_async(self._elevate_call(password)))

    @staticmethod
    def _elevate_call(password: str) -> dict[str, Any]:
        return {"method": "post", "url": ELEVATE_PATH, "json": {"Password": password}}

    def _elevated(self, response: httpx2.Response) -> None:
        self._elevation = _read_answer(response, lambda answer: answer.json()["Elevation"])

    @staticmethod
    def _sign_in_call(body: AuthenticateRequest) -> dict[str, Any]:
        return {"method": "post", "url": AUTHENTICATE_PATH, "json": body.to_dict()}

    def _signed_in(self, response: httpx2.Response) -> AuthenticateResult:
        result = _read_answer(response, lambda answer: AuthenticateResult.from_dict(answer.json()))
        if not result.token:
            raise AuthenticationError("The Admiral gave no session token.", response.status_code)
        self.session_token = result.token
        return result

    # Requests

    def credential_headers(self) -> dict[str, str]:
        """The headers that say who calls, and which contract this package speaks."""
        own = {CONTRACT_HEADER: CONTRACT_VERSION}
        if self._session_token:
            own["X-Token"] = self._session_token
            if self._elevation:
                own[ELEVATION_HEADER] = self._elevation
        elif self._bearer:
            own["Authorization"] = f"Bearer {self._bearer}"
        return own

    def call(self, arguments: Mapping[str, Any], read: Callable[[httpx2.Response], T]) -> T:
        """Send one request and read its answer. What every generated call does."""
        return _read_answer(self.request(arguments), read)

    async def call_async(self, arguments: Mapping[str, Any], read: Callable[[httpx2.Response], T]) -> T:
        """The asynchronous form of call."""
        return _read_answer(await self.request_async(arguments), read)

    def request(self, arguments: Mapping[str, Any]) -> httpx2.Response:
        """
        Send one request, for a route without a generated call. `arguments` are those of httpx2.Client.request, with the
        path as its url.

        :raises ArmadaApiError: The Admiral answered with a status from 400 on.
        :raises ArmadaConnectionError: No answer arrived.
        """
        return self._send(arguments)

    async def request_async(self, arguments: Mapping[str, Any]) -> httpx2.Response:
        """The asynchronous form of request."""
        return await self._send_async(arguments)

    def _send(self, call: Mapping[str, Any], *, signing_in: bool = False) -> httpx2.Response:
        if call["url"] != HEALTH_PATH:
            self.ensure_contract()
        try:
            response = self._plain().request(**self._complete(call, signing_in))
        except httpx2.TransportError as error:
            raise _connection_error(error) from error
        return self._checked(call, response)

    async def _send_async(self, call: Mapping[str, Any], *, signing_in: bool = False) -> httpx2.Response:
        if call["url"] != HEALTH_PATH:
            await self.ensure_contract_async()
        try:
            response = await self._asynchronous().request(**self._complete(call, signing_in))
        except httpx2.TransportError as error:
            raise _connection_error(error) from error
        return self._checked(call, response)

    def _complete(self, call: Mapping[str, Any], signing_in: bool = False) -> dict[str, Any]:
        # A session that ended must not stand in the way of the password that starts a new one.
        own = {CONTRACT_HEADER: CONTRACT_VERSION} if signing_in else self.credential_headers()
        url = self.base_url + call["url"]
        if call.get("params"):
            url += "?" + query_text(call["params"])
        return {
            **{name: value for name, value in call.items() if name != "params"},
            "url": url,
            "headers": {**self._extra_headers, **call.get("headers", {}), **own},
        }

    def _checked(self, call: Mapping[str, Any], response: httpx2.Response) -> httpx2.Response:
        if response.status_code >= 400:
            default = "The credential is missing or not valid." if response.status_code == 401 else None
            if call["url"] == AUTHENTICATE_PATH and response.status_code == 401:
                default = "The Admiral did not accept the sign-in."
            error = error_of(
                response.status_code, response.content, response.headers.get("Retry-After"), default=default
            )
            if isinstance(error, ContractMismatchError):
                self._contract_confirmed = False
            raise error
        if call["url"] == HEALTH_PATH:
            self._contract_confirmed = self._read_health(response) or self._contract_confirmed
        return response

    # The contract

    def ensure_contract(self) -> None:
        """
        Read the Admiral's contract, unless it is known to fit. Every call does this first. An answer that says nothing
        about the contract is not a mismatch: the call itself then reports what is wrong, and the next one checks again.

        :raises ContractMismatchError: The two sides speak different contracts.
        """
        if not self._check_contract or self._contract_confirmed:
            return
        with self._contract_lock:
            if self._contract_confirmed:
                return
            try:
                response = self._plain().request(**self._health_call())
            except httpx2.TransportError:
                return
            self._contract_confirmed = self._read_health(response, refuse=True)

    async def ensure_contract_async(self) -> None:
        """The asynchronous form of ensure_contract."""
        if not self._check_contract or self._contract_confirmed:
            return
        async with self._contract_lock_async:
            if self._contract_confirmed:
                return
            try:
                response = await self._asynchronous().request(**self._health_call())
            except httpx2.TransportError:
                return
            self._contract_confirmed = self._read_health(response, refuse=True)

    def reset_contract_check(self) -> None:
        """Check again before the next call, for when another Admiral answers at the same address."""
        self._contract_confirmed = False

    def _health_call(self) -> dict[str, Any]:
        return {**self._complete({"method": "get", "url": HEALTH_PATH}), "timeout": CONTRACT_CHECK_TIMEOUT}

    @staticmethod
    def _read_health(response: httpx2.Response, refuse: bool = False) -> bool:
        """Whether the health says that the two sides fit."""
        try:
            health = response.json() if response.is_success else None
        except ValueError:
            return False
        if not is_health(health):
            return False
        problem = problem_of_health(health)
        if problem is not None and refuse:
            raise ContractMismatchError(problem)
        return problem is None

    # Opening and closing

    def _plain(self) -> httpx2.Client:
        with self._open_lock:
            if self._http is None:
                self._http = httpx2.Client(timeout=self.timeout, verify=self.verify, transport=self._transport)
            return self._http

    def _asynchronous(self) -> httpx2.AsyncClient:
        with self._open_lock:
            if self._async_http is None:
                self._async_http = httpx2.AsyncClient(
                    timeout=self.timeout, verify=self.verify, transport=self._async_transport
                )
            return self._async_http

    def close(self) -> None:
        """Close the connections of plain calls."""
        if self._http is not None:
            self._http.close()
            self._http = None

    async def close_async(self) -> None:
        """Close all connections."""
        self.close()
        if self._async_http is not None:
            await self._async_http.aclose()
            self._async_http = None

    def __enter__(self) -> Self:
        return self

    def __exit__(
        self, kind: type[BaseException] | None, error: BaseException | None, trace: TracebackType | None
    ) -> None:
        self.close()

    async def __aenter__(self) -> Self:
        return self

    async def __aexit__(
        self, kind: type[BaseException] | None, error: BaseException | None, trace: TracebackType | None
    ) -> None:
        await self.close_async()


def _connection_error(error: httpx2.TransportError) -> ArmadaConnectionError:
    if isinstance(error, httpx2.TimeoutException):
        return ArmadaTimeoutError("The Admiral did not answer in time.")
    return ArmadaConnectionError(f"The Admiral could not be reached: {error}")


def _read_answer(response: httpx2.Response, read: Callable[[httpx2.Response], T]) -> T:
    try:
        return read(response)
    except (AttributeError, KeyError, TypeError, ValueError) as error:
        # A page of a proxy in between, for example.
        raise UnexpectedAnswerError(response.status_code, response.content) from error
