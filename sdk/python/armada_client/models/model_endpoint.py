from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.endpoint_health_status_enum import EndpointHealthStatusEnum
from ..models.model_endpoint_auth_type_enum import ModelEndpointAuthTypeEnum
from ..models.model_endpoint_kind_enum import ModelEndpointKindEnum
from ..models.model_provider_enum import ModelProviderEnum
from ..models.scope_enum import ScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.inference_options import InferenceOptions
    from ..models.model_endpoint_header import ModelEndpointHeader
    from ..models.model_endpoint_health_record import ModelEndpointHealthRecord


T = TypeVar("T", bound="ModelEndpoint")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Kind",
    "Scope",
    "Provider",
    "BaseUrl",
    "Dimensionality",
    "TimeoutMs",
    "Enabled",
    "InferenceOptions",
    "HasApiKey",
    "AuthType",
    "Headers",
    "HealthStatus",
    "HealthHistory",
    "UptimePercentage",
    "ConsecutiveSuccesses",
    "ConsecutiveFailures",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "Model",
    "Region",
    "Project",
    "ApiVersion",
    "AccessKeyId",
    "AuthUsername",
    "AuthHeaderName",
    "AuthQueryParameter",
    "LastHealthCheckUtc",
    "LastHealthError",
    "LastLatencyMs",
    "DiscoveredContextLength",
    "DiscoveredContextSource",
    "ContextDiscoveredUtc",
    "FirstHealthCheckUtc",
    "LastHealthyUtc",
    "LastUnhealthyUtc",
)


@_attrs_define
class ModelEndpoint:
    """
    Attributes:
        id (str):
        name (str):
        kind (ModelEndpointKindEnum):
        scope (ScopeEnum):
        provider (ModelProviderEnum):
        base_url (str):
        dimensionality (int):
        timeout_ms (int):
        enabled (bool):
        inference_options (InferenceOptions):
        has_api_key (bool):
        auth_type (ModelEndpointAuthTypeEnum):
        headers (list[ModelEndpointHeader]):
        health_status (EndpointHealthStatusEnum):
        health_history (list[ModelEndpointHealthRecord]):
        uptime_percentage (float):
        consecutive_successes (int):
        consecutive_failures (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        model (None | str | Unset):
        region (None | str | Unset):
        project (None | str | Unset):
        api_version (None | str | Unset):
        access_key_id (None | str | Unset):
        auth_username (None | str | Unset):
        auth_header_name (None | str | Unset):
        auth_query_parameter (None | str | Unset):
        last_health_check_utc (datetime.datetime | None | Unset):
        last_health_error (None | str | Unset):
        last_latency_ms (int | None | Unset):
        discovered_context_length (int | None | Unset):
        discovered_context_source (None | str | Unset):
        context_discovered_utc (datetime.datetime | None | Unset):
        first_health_check_utc (datetime.datetime | None | Unset):
        last_healthy_utc (datetime.datetime | None | Unset):
        last_unhealthy_utc (datetime.datetime | None | Unset):
    """

    id: str
    name: str
    kind: ModelEndpointKindEnum
    scope: ScopeEnum
    provider: ModelProviderEnum
    base_url: str
    dimensionality: int
    timeout_ms: int
    enabled: bool
    inference_options: InferenceOptions
    has_api_key: bool
    auth_type: ModelEndpointAuthTypeEnum
    headers: list[ModelEndpointHeader]
    health_status: EndpointHealthStatusEnum
    health_history: list[ModelEndpointHealthRecord]
    uptime_percentage: float
    consecutive_successes: int
    consecutive_failures: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    region: None | str | Unset = UNSET
    project: None | str | Unset = UNSET
    api_version: None | str | Unset = UNSET
    access_key_id: None | str | Unset = UNSET
    auth_username: None | str | Unset = UNSET
    auth_header_name: None | str | Unset = UNSET
    auth_query_parameter: None | str | Unset = UNSET
    last_health_check_utc: datetime.datetime | None | Unset = UNSET
    last_health_error: None | str | Unset = UNSET
    last_latency_ms: int | None | Unset = UNSET
    discovered_context_length: int | None | Unset = UNSET
    discovered_context_source: None | str | Unset = UNSET
    context_discovered_utc: datetime.datetime | None | Unset = UNSET
    first_health_check_utc: datetime.datetime | None | Unset = UNSET
    last_healthy_utc: datetime.datetime | None | Unset = UNSET
    last_unhealthy_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        kind = self.kind.value

        scope = self.scope.value

        provider = self.provider.value

        base_url = self.base_url

        dimensionality = self.dimensionality

        timeout_ms = self.timeout_ms

        enabled = self.enabled

        inference_options = self.inference_options.to_dict()

        has_api_key = self.has_api_key

        auth_type = self.auth_type.value

        headers = []
        for headers_item_data in self.headers:
            headers_item = headers_item_data.to_dict()
            headers.append(headers_item)

        health_status = self.health_status.value

        health_history = []
        for health_history_item_data in self.health_history:
            health_history_item = health_history_item_data.to_dict()
            health_history.append(health_history_item)

        uptime_percentage = self.uptime_percentage

        consecutive_successes = self.consecutive_successes

        consecutive_failures = self.consecutive_failures

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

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

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        region: None | str | Unset
        if isinstance(self.region, Unset):
            region = UNSET
        else:
            region = self.region

        project: None | str | Unset
        if isinstance(self.project, Unset):
            project = UNSET
        else:
            project = self.project

        api_version: None | str | Unset
        if isinstance(self.api_version, Unset):
            api_version = UNSET
        else:
            api_version = self.api_version

        access_key_id: None | str | Unset
        if isinstance(self.access_key_id, Unset):
            access_key_id = UNSET
        else:
            access_key_id = self.access_key_id

        auth_username: None | str | Unset
        if isinstance(self.auth_username, Unset):
            auth_username = UNSET
        else:
            auth_username = self.auth_username

        auth_header_name: None | str | Unset
        if isinstance(self.auth_header_name, Unset):
            auth_header_name = UNSET
        else:
            auth_header_name = self.auth_header_name

        auth_query_parameter: None | str | Unset
        if isinstance(self.auth_query_parameter, Unset):
            auth_query_parameter = UNSET
        else:
            auth_query_parameter = self.auth_query_parameter

        last_health_check_utc: None | str | Unset
        if isinstance(self.last_health_check_utc, Unset):
            last_health_check_utc = UNSET
        elif isinstance(self.last_health_check_utc, datetime.datetime):
            last_health_check_utc = utc_text(self.last_health_check_utc)
        else:
            last_health_check_utc = self.last_health_check_utc

        last_health_error: None | str | Unset
        if isinstance(self.last_health_error, Unset):
            last_health_error = UNSET
        else:
            last_health_error = self.last_health_error

        last_latency_ms: int | None | Unset
        if isinstance(self.last_latency_ms, Unset):
            last_latency_ms = UNSET
        else:
            last_latency_ms = self.last_latency_ms

        discovered_context_length: int | None | Unset
        if isinstance(self.discovered_context_length, Unset):
            discovered_context_length = UNSET
        else:
            discovered_context_length = self.discovered_context_length

        discovered_context_source: None | str | Unset
        if isinstance(self.discovered_context_source, Unset):
            discovered_context_source = UNSET
        else:
            discovered_context_source = self.discovered_context_source

        context_discovered_utc: None | str | Unset
        if isinstance(self.context_discovered_utc, Unset):
            context_discovered_utc = UNSET
        elif isinstance(self.context_discovered_utc, datetime.datetime):
            context_discovered_utc = utc_text(self.context_discovered_utc)
        else:
            context_discovered_utc = self.context_discovered_utc

        first_health_check_utc: None | str | Unset
        if isinstance(self.first_health_check_utc, Unset):
            first_health_check_utc = UNSET
        elif isinstance(self.first_health_check_utc, datetime.datetime):
            first_health_check_utc = utc_text(self.first_health_check_utc)
        else:
            first_health_check_utc = self.first_health_check_utc

        last_healthy_utc: None | str | Unset
        if isinstance(self.last_healthy_utc, Unset):
            last_healthy_utc = UNSET
        elif isinstance(self.last_healthy_utc, datetime.datetime):
            last_healthy_utc = utc_text(self.last_healthy_utc)
        else:
            last_healthy_utc = self.last_healthy_utc

        last_unhealthy_utc: None | str | Unset
        if isinstance(self.last_unhealthy_utc, Unset):
            last_unhealthy_utc = UNSET
        elif isinstance(self.last_unhealthy_utc, datetime.datetime):
            last_unhealthy_utc = utc_text(self.last_unhealthy_utc)
        else:
            last_unhealthy_utc = self.last_unhealthy_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Kind": kind,
                "Scope": scope,
                "Provider": provider,
                "BaseUrl": base_url,
                "Dimensionality": dimensionality,
                "TimeoutMs": timeout_ms,
                "Enabled": enabled,
                "InferenceOptions": inference_options,
                "HasApiKey": has_api_key,
                "AuthType": auth_type,
                "Headers": headers,
                "HealthStatus": health_status,
                "HealthHistory": health_history,
                "UptimePercentage": uptime_percentage,
                "ConsecutiveSuccesses": consecutive_successes,
                "ConsecutiveFailures": consecutive_failures,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if model is not UNSET:
            field_dict["Model"] = model
        if region is not UNSET:
            field_dict["Region"] = region
        if project is not UNSET:
            field_dict["Project"] = project
        if api_version is not UNSET:
            field_dict["ApiVersion"] = api_version
        if access_key_id is not UNSET:
            field_dict["AccessKeyId"] = access_key_id
        if auth_username is not UNSET:
            field_dict["AuthUsername"] = auth_username
        if auth_header_name is not UNSET:
            field_dict["AuthHeaderName"] = auth_header_name
        if auth_query_parameter is not UNSET:
            field_dict["AuthQueryParameter"] = auth_query_parameter
        if last_health_check_utc is not UNSET:
            field_dict["LastHealthCheckUtc"] = last_health_check_utc
        if last_health_error is not UNSET:
            field_dict["LastHealthError"] = last_health_error
        if last_latency_ms is not UNSET:
            field_dict["LastLatencyMs"] = last_latency_ms
        if discovered_context_length is not UNSET:
            field_dict["DiscoveredContextLength"] = discovered_context_length
        if discovered_context_source is not UNSET:
            field_dict["DiscoveredContextSource"] = discovered_context_source
        if context_discovered_utc is not UNSET:
            field_dict["ContextDiscoveredUtc"] = context_discovered_utc
        if first_health_check_utc is not UNSET:
            field_dict["FirstHealthCheckUtc"] = first_health_check_utc
        if last_healthy_utc is not UNSET:
            field_dict["LastHealthyUtc"] = last_healthy_utc
        if last_unhealthy_utc is not UNSET:
            field_dict["LastUnhealthyUtc"] = last_unhealthy_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.inference_options import InferenceOptions  # noqa: PLC0415
        from ..models.model_endpoint_header import ModelEndpointHeader  # noqa: PLC0415
        from ..models.model_endpoint_health_record import ModelEndpointHealthRecord  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        kind = ModelEndpointKindEnum(d.pop("Kind"))

        scope = ScopeEnum(d.pop("Scope"))

        provider = ModelProviderEnum(d.pop("Provider"))

        base_url = d.pop("BaseUrl")

        dimensionality = d.pop("Dimensionality")

        timeout_ms = d.pop("TimeoutMs")

        enabled = d.pop("Enabled")

        inference_options = InferenceOptions.from_dict(d.pop("InferenceOptions"))

        has_api_key = d.pop("HasApiKey")

        auth_type = ModelEndpointAuthTypeEnum(d.pop("AuthType"))

        headers = []
        _headers = d.pop("Headers")
        for headers_item_data in _headers:
            headers_item = ModelEndpointHeader.from_dict(headers_item_data)

            headers.append(headers_item)

        health_status = EndpointHealthStatusEnum(d.pop("HealthStatus"))

        health_history = []
        _health_history = d.pop("HealthHistory")
        for health_history_item_data in _health_history:
            health_history_item = ModelEndpointHealthRecord.from_dict(health_history_item_data)

            health_history.append(health_history_item)

        uptime_percentage = d.pop("UptimePercentage")

        consecutive_successes = d.pop("ConsecutiveSuccesses")

        consecutive_failures = d.pop("ConsecutiveFailures")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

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

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_region(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        region = _parse_region(d.pop("Region", UNSET))

        def _parse_project(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        project = _parse_project(d.pop("Project", UNSET))

        def _parse_api_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        api_version = _parse_api_version(d.pop("ApiVersion", UNSET))

        def _parse_access_key_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        access_key_id = _parse_access_key_id(d.pop("AccessKeyId", UNSET))

        def _parse_auth_username(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        auth_username = _parse_auth_username(d.pop("AuthUsername", UNSET))

        def _parse_auth_header_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        auth_header_name = _parse_auth_header_name(d.pop("AuthHeaderName", UNSET))

        def _parse_auth_query_parameter(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        auth_query_parameter = _parse_auth_query_parameter(d.pop("AuthQueryParameter", UNSET))

        def _parse_last_health_check_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_health_check_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_health_check_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_health_check_utc = _parse_last_health_check_utc(d.pop("LastHealthCheckUtc", UNSET))

        def _parse_last_health_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_health_error = _parse_last_health_error(d.pop("LastHealthError", UNSET))

        def _parse_last_latency_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        last_latency_ms = _parse_last_latency_ms(d.pop("LastLatencyMs", UNSET))

        def _parse_discovered_context_length(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        discovered_context_length = _parse_discovered_context_length(d.pop("DiscoveredContextLength", UNSET))

        def _parse_discovered_context_source(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        discovered_context_source = _parse_discovered_context_source(d.pop("DiscoveredContextSource", UNSET))

        def _parse_context_discovered_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                context_discovered_utc_type_0 = datetime.datetime.fromisoformat(data)

                return context_discovered_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        context_discovered_utc = _parse_context_discovered_utc(d.pop("ContextDiscoveredUtc", UNSET))

        def _parse_first_health_check_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                first_health_check_utc_type_0 = datetime.datetime.fromisoformat(data)

                return first_health_check_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        first_health_check_utc = _parse_first_health_check_utc(d.pop("FirstHealthCheckUtc", UNSET))

        def _parse_last_healthy_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_healthy_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_healthy_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_healthy_utc = _parse_last_healthy_utc(d.pop("LastHealthyUtc", UNSET))

        def _parse_last_unhealthy_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_unhealthy_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_unhealthy_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_unhealthy_utc = _parse_last_unhealthy_utc(d.pop("LastUnhealthyUtc", UNSET))

        model_endpoint = cls(
            id=id,
            name=name,
            kind=kind,
            scope=scope,
            provider=provider,
            base_url=base_url,
            dimensionality=dimensionality,
            timeout_ms=timeout_ms,
            enabled=enabled,
            inference_options=inference_options,
            has_api_key=has_api_key,
            auth_type=auth_type,
            headers=headers,
            health_status=health_status,
            health_history=health_history,
            uptime_percentage=uptime_percentage,
            consecutive_successes=consecutive_successes,
            consecutive_failures=consecutive_failures,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            model=model,
            region=region,
            project=project,
            api_version=api_version,
            access_key_id=access_key_id,
            auth_username=auth_username,
            auth_header_name=auth_header_name,
            auth_query_parameter=auth_query_parameter,
            last_health_check_utc=last_health_check_utc,
            last_health_error=last_health_error,
            last_latency_ms=last_latency_ms,
            discovered_context_length=discovered_context_length,
            discovered_context_source=discovered_context_source,
            context_discovered_utc=context_discovered_utc,
            first_health_check_utc=first_health_check_utc,
            last_healthy_utc=last_healthy_utc,
            last_unhealthy_utc=last_unhealthy_utc,
        )

        model_endpoint.additional_properties = d
        return model_endpoint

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
