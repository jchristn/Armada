from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RequestHistoryEntry")

_WIRE_NAMES = camel_names(
    "Id",
    "Method",
    "Route",
    "StatusCode",
    "DurationMs",
    "RequestSizeBytes",
    "ResponseSizeBytes",
    "IsSuccess",
    "CreatedUtc",
    "TenantId",
    "UserId",
    "CredentialId",
    "PrincipalDisplay",
    "AuthMethod",
    "RouteTemplate",
    "QueryString",
    "RequestContentType",
    "ResponseContentType",
    "ClientIp",
    "CorrelationId",
)


@_attrs_define
class RequestHistoryEntry:
    """
    Attributes:
        id (str):
        method (str):
        route (str):
        status_code (int):
        duration_ms (float):
        request_size_bytes (int):
        response_size_bytes (int):
        is_success (bool):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        credential_id (None | str | Unset):
        principal_display (None | str | Unset):
        auth_method (None | str | Unset):
        route_template (None | str | Unset):
        query_string (None | str | Unset):
        request_content_type (None | str | Unset):
        response_content_type (None | str | Unset):
        client_ip (None | str | Unset):
        correlation_id (None | str | Unset):
    """

    id: str
    method: str
    route: str
    status_code: int
    duration_ms: float
    request_size_bytes: int
    response_size_bytes: int
    is_success: bool
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    credential_id: None | str | Unset = UNSET
    principal_display: None | str | Unset = UNSET
    auth_method: None | str | Unset = UNSET
    route_template: None | str | Unset = UNSET
    query_string: None | str | Unset = UNSET
    request_content_type: None | str | Unset = UNSET
    response_content_type: None | str | Unset = UNSET
    client_ip: None | str | Unset = UNSET
    correlation_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        method = self.method

        route = self.route

        status_code = self.status_code

        duration_ms = self.duration_ms

        request_size_bytes = self.request_size_bytes

        response_size_bytes = self.response_size_bytes

        is_success = self.is_success

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        credential_id: None | str | Unset
        if isinstance(self.credential_id, Unset):
            credential_id = UNSET
        else:
            credential_id = self.credential_id

        principal_display: None | str | Unset
        if isinstance(self.principal_display, Unset):
            principal_display = UNSET
        else:
            principal_display = self.principal_display

        auth_method: None | str | Unset
        if isinstance(self.auth_method, Unset):
            auth_method = UNSET
        else:
            auth_method = self.auth_method

        route_template: None | str | Unset
        if isinstance(self.route_template, Unset):
            route_template = UNSET
        else:
            route_template = self.route_template

        query_string: None | str | Unset
        if isinstance(self.query_string, Unset):
            query_string = UNSET
        else:
            query_string = self.query_string

        request_content_type: None | str | Unset
        if isinstance(self.request_content_type, Unset):
            request_content_type = UNSET
        else:
            request_content_type = self.request_content_type

        response_content_type: None | str | Unset
        if isinstance(self.response_content_type, Unset):
            response_content_type = UNSET
        else:
            response_content_type = self.response_content_type

        client_ip: None | str | Unset
        if isinstance(self.client_ip, Unset):
            client_ip = UNSET
        else:
            client_ip = self.client_ip

        correlation_id: None | str | Unset
        if isinstance(self.correlation_id, Unset):
            correlation_id = UNSET
        else:
            correlation_id = self.correlation_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Method": method,
                "Route": route,
                "StatusCode": status_code,
                "DurationMs": duration_ms,
                "RequestSizeBytes": request_size_bytes,
                "ResponseSizeBytes": response_size_bytes,
                "IsSuccess": is_success,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if credential_id is not UNSET:
            field_dict["CredentialId"] = credential_id
        if principal_display is not UNSET:
            field_dict["PrincipalDisplay"] = principal_display
        if auth_method is not UNSET:
            field_dict["AuthMethod"] = auth_method
        if route_template is not UNSET:
            field_dict["RouteTemplate"] = route_template
        if query_string is not UNSET:
            field_dict["QueryString"] = query_string
        if request_content_type is not UNSET:
            field_dict["RequestContentType"] = request_content_type
        if response_content_type is not UNSET:
            field_dict["ResponseContentType"] = response_content_type
        if client_ip is not UNSET:
            field_dict["ClientIp"] = client_ip
        if correlation_id is not UNSET:
            field_dict["CorrelationId"] = correlation_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        method = d.pop("Method")

        route = d.pop("Route")

        status_code = d.pop("StatusCode")

        duration_ms = d.pop("DurationMs")

        request_size_bytes = d.pop("RequestSizeBytes")

        response_size_bytes = d.pop("ResponseSizeBytes")

        is_success = d.pop("IsSuccess")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_credential_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        credential_id = _parse_credential_id(d.pop("CredentialId", UNSET))

        def _parse_principal_display(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        principal_display = _parse_principal_display(d.pop("PrincipalDisplay", UNSET))

        def _parse_auth_method(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        auth_method = _parse_auth_method(d.pop("AuthMethod", UNSET))

        def _parse_route_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        route_template = _parse_route_template(d.pop("RouteTemplate", UNSET))

        def _parse_query_string(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        query_string = _parse_query_string(d.pop("QueryString", UNSET))

        def _parse_request_content_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        request_content_type = _parse_request_content_type(d.pop("RequestContentType", UNSET))

        def _parse_response_content_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        response_content_type = _parse_response_content_type(d.pop("ResponseContentType", UNSET))

        def _parse_client_ip(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        client_ip = _parse_client_ip(d.pop("ClientIp", UNSET))

        def _parse_correlation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        correlation_id = _parse_correlation_id(d.pop("CorrelationId", UNSET))

        request_history_entry = cls(
            id=id,
            method=method,
            route=route,
            status_code=status_code,
            duration_ms=duration_ms,
            request_size_bytes=request_size_bytes,
            response_size_bytes=response_size_bytes,
            is_success=is_success,
            created_utc=created_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            credential_id=credential_id,
            principal_display=principal_display,
            auth_method=auth_method,
            route_template=route_template,
            query_string=query_string,
            request_content_type=request_content_type,
            response_content_type=response_content_type,
            client_ip=client_ip,
            correlation_id=correlation_id,
        )

        request_history_entry.additional_properties = d
        return request_history_entry

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
