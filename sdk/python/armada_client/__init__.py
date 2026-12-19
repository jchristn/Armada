"""
Python client for an Armada Admiral. The calls are in armada_client.api, one module for each route, and the types they take
and return in armada_client.models; both are generated from the Admiral's OpenAPI document. See README.md.
"""

from .client import ArmadaClient
from .contract import CONTRACT_VERSION
from .exceptions import (
    ArmadaApiError,
    ArmadaConnectionError,
    ArmadaError,
    ArmadaTimeoutError,
    AuthenticationError,
    ContractMismatchError,
    ElevationRequiredError,
    UnexpectedAnswerError,
)
from .paging import iterate, iterate_async
from .socket import ArmadaSocket, SocketEvent
from .uploads import upload_artifact, upload_artifact_async

__all__ = [
    "CONTRACT_VERSION",
    "ArmadaApiError",
    "ArmadaClient",
    "ArmadaConnectionError",
    "ArmadaError",
    "ArmadaSocket",
    "ArmadaTimeoutError",
    "AuthenticationError",
    "ContractMismatchError",
    "ElevationRequiredError",
    "SocketEvent",
    "UnexpectedAnswerError",
    "iterate",
    "iterate_async",
    "upload_artifact",
    "upload_artifact_async",
]
