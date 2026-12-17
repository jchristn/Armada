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
    from ..models.inference_options_input import InferenceOptionsInput
    from ..models.model_endpoint_header_input import ModelEndpointHeaderInput
    from ..models.model_endpoint_health_record_input import ModelEndpointHealthRecordInput


T = TypeVar("T", bound="ModelEndpointInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "Name",
    "Kind",
    "Scope",
    "Provider",
    "BaseUrl",
    "Model",
    "Region",
    "Project",
    "ApiVersion",
    "AccessKeyId",
    "Dimensionality",
    "TimeoutMs",
    "Enabled",
    "InferenceOptions",
    "HasApiKey",
    "apiKey",
    "AuthType",
    "AuthUsername",
    "AuthHeaderName",
    "AuthQueryParameter",
    "Headers",
    "HealthStatus",
    "LastHealthCheckUtc",
    "LastHealthError",
    "LastLatencyMs",
    "DiscoveredContextLength",
    "DiscoveredContextSource",
    "ContextDiscoveredUtc",
    "HealthHistory",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class ModelEndpointInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        name (str | Unset):
        kind (ModelEndpointKindEnum | Unset):
        scope (ScopeEnum | Unset):
        provider (ModelProviderEnum | Unset):
        base_url (str | Unset):
        model (None | str | Unset):
        region (None | str | Unset):
        project (None | str | Unset):
        api_version (None | str | Unset):
        access_key_id (None | str | Unset):
        dimensionality (int | Unset):
        timeout_ms (int | Unset):
        enabled (bool | Unset):
        inference_options (InferenceOptionsInput | Unset):
        has_api_key (bool | Unset):
        api_key (None | str | Unset):
        auth_type (ModelEndpointAuthTypeEnum | Unset):
        auth_username (None | str | Unset):
        auth_header_name (None | str | Unset):
        auth_query_parameter (None | str | Unset):
        headers (list[ModelEndpointHeaderInput] | Unset):
        health_status (EndpointHealthStatusEnum | Unset):
        last_health_check_utc (datetime.datetime | None | Unset):
        last_health_error (None | str | Unset):
        last_latency_ms (int | None | Unset):
        discovered_context_length (int | None | Unset):
        discovered_context_source (None | str | Unset):
        context_discovered_utc (datetime.datetime | None | Unset):
        health_history (list[ModelEndpointHealthRecordInput] | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    name: str | Unset = UNSET
    kind: ModelEndpointKindEnum | Unset = UNSET
    scope: ScopeEnum | Unset = UNSET
    provider: ModelProviderEnum | Unset = UNSET
    base_url: str | Unset = UNSET
    model: None | str | Unset = UNSET
    region: None | str | Unset = UNSET
    project: None | str | Unset = UNSET
    api_version: None | str | Unset = UNSET
    access_key_id: None | str | Unset = UNSET
    dimensionality: int | Unset = UNSET
    timeout_ms: int | Unset = UNSET
    enabled: bool | Unset = UNSET
    inference_options: InferenceOptionsInput | Unset = UNSET
    has_api_key: bool | Unset = UNSET
    api_key: None | str | Unset = UNSET
    auth_type: ModelEndpointAuthTypeEnum | Unset = UNSET
    auth_username: None | str | Unset = UNSET
    auth_header_name: None | str | Unset = UNSET
    auth_query_parameter: None | str | Unset = UNSET
    headers: list[ModelEndpointHeaderInput] | Unset = UNSET
    health_status: EndpointHealthStatusEnum | Unset = UNSET
    last_health_check_utc: datetime.datetime | None | Unset = UNSET
    last_health_error: None | str | Unset = UNSET
    last_latency_ms: int | None | Unset = UNSET
    discovered_context_length: int | None | Unset = UNSET
    discovered_context_source: None | str | Unset = UNSET
    context_discovered_utc: datetime.datetime | None | Unset = UNSET
    health_history: list[ModelEndpointHealthRecordInput] | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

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

        name = self.name

        kind: str | Unset = UNSET
        if not isinstance(self.kind, Unset):
            kind = self.kind.value

        scope: str | Unset = UNSET
        if not isinstance(self.scope, Unset):
            scope = self.scope.value

        provider: str | Unset = UNSET
        if not isinstance(self.provider, Unset):
            provider = self.provider.value

        base_url = self.base_url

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

        dimensionality = self.dimensionality

        timeout_ms = self.timeout_ms

        enabled = self.enabled

        inference_options: dict[str, Any] | Unset = UNSET
        if not isinstance(self.inference_options, Unset):
            inference_options = self.inference_options.to_dict()

        has_api_key = self.has_api_key

        api_key: None | str | Unset
        if isinstance(self.api_key, Unset):
            api_key = UNSET
        else:
            api_key = self.api_key

        auth_type: str | Unset = UNSET
        if not isinstance(self.auth_type, Unset):
            auth_type = self.auth_type.value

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

        headers: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.headers, Unset):
            headers = []
            for headers_item_data in self.headers:
                headers_item = headers_item_data.to_dict()
                headers.append(headers_item)

        health_status: str | Unset = UNSET
        if not isinstance(self.health_status, Unset):
            health_status = self.health_status.value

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

        health_history: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.health_history, Unset):
            health_history = []
            for health_history_item_data in self.health_history:
                health_history_item = health_history_item_data.to_dict()
                health_history.append(health_history_item)

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if name is not UNSET:
            field_dict["Name"] = name
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if base_url is not UNSET:
            field_dict["BaseUrl"] = base_url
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
        if dimensionality is not UNSET:
            field_dict["Dimensionality"] = dimensionality
        if timeout_ms is not UNSET:
            field_dict["TimeoutMs"] = timeout_ms
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if inference_options is not UNSET:
            field_dict["InferenceOptions"] = inference_options
        if has_api_key is not UNSET:
            field_dict["HasApiKey"] = has_api_key
        if api_key is not UNSET:
            field_dict["apiKey"] = api_key
        if auth_type is not UNSET:
            field_dict["AuthType"] = auth_type
        if auth_username is not UNSET:
            field_dict["AuthUsername"] = auth_username
        if auth_header_name is not UNSET:
            field_dict["AuthHeaderName"] = auth_header_name
        if auth_query_parameter is not UNSET:
            field_dict["AuthQueryParameter"] = auth_query_parameter
        if headers is not UNSET:
            field_dict["Headers"] = headers
        if health_status is not UNSET:
            field_dict["HealthStatus"] = health_status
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
        if health_history is not UNSET:
            field_dict["HealthHistory"] = health_history
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.inference_options_input import InferenceOptionsInput  # noqa: PLC0415
        from ..models.model_endpoint_header_input import ModelEndpointHeaderInput  # noqa: PLC0415
        from ..models.model_endpoint_health_record_input import ModelEndpointHealthRecordInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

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

        name = d.pop("Name", UNSET)

        _kind = d.pop("Kind", UNSET)
        kind: ModelEndpointKindEnum | Unset
        if isinstance(_kind, Unset):
            kind = UNSET
        else:
            kind = ModelEndpointKindEnum(_kind)

        _scope = d.pop("Scope", UNSET)
        scope: ScopeEnum | Unset
        if isinstance(_scope, Unset):
            scope = UNSET
        else:
            scope = ScopeEnum(_scope)

        _provider = d.pop("Provider", UNSET)
        provider: ModelProviderEnum | Unset
        if isinstance(_provider, Unset):
            provider = UNSET
        else:
            provider = ModelProviderEnum(_provider)

        base_url = d.pop("BaseUrl", UNSET)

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

        dimensionality = d.pop("Dimensionality", UNSET)

        timeout_ms = d.pop("TimeoutMs", UNSET)

        enabled = d.pop("Enabled", UNSET)

        _inference_options = d.pop("InferenceOptions", UNSET)
        inference_options: InferenceOptionsInput | Unset
        if isinstance(_inference_options, Unset):
            inference_options = UNSET
        else:
            inference_options = InferenceOptionsInput.from_dict(_inference_options)

        has_api_key = d.pop("HasApiKey", UNSET)

        def _parse_api_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        api_key = _parse_api_key(d.pop("apiKey", UNSET))

        _auth_type = d.pop("AuthType", UNSET)
        auth_type: ModelEndpointAuthTypeEnum | Unset
        if isinstance(_auth_type, Unset):
            auth_type = UNSET
        else:
            auth_type = ModelEndpointAuthTypeEnum(_auth_type)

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

        _headers = d.pop("Headers", UNSET)
        headers: list[ModelEndpointHeaderInput] | Unset = UNSET
        if _headers is not UNSET:
            headers = []
            for headers_item_data in _headers:
                headers_item = ModelEndpointHeaderInput.from_dict(headers_item_data)

                headers.append(headers_item)

        _health_status = d.pop("HealthStatus", UNSET)
        health_status: EndpointHealthStatusEnum | Unset
        if isinstance(_health_status, Unset):
            health_status = UNSET
        else:
            health_status = EndpointHealthStatusEnum(_health_status)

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

        _health_history = d.pop("HealthHistory", UNSET)
        health_history: list[ModelEndpointHealthRecordInput] | Unset = UNSET
        if _health_history is not UNSET:
            health_history = []
            for health_history_item_data in _health_history:
                health_history_item = ModelEndpointHealthRecordInput.from_dict(health_history_item_data)

                health_history.append(health_history_item)

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        model_endpoint_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            name=name,
            kind=kind,
            scope=scope,
            provider=provider,
            base_url=base_url,
            model=model,
            region=region,
            project=project,
            api_version=api_version,
            access_key_id=access_key_id,
            dimensionality=dimensionality,
            timeout_ms=timeout_ms,
            enabled=enabled,
            inference_options=inference_options,
            has_api_key=has_api_key,
            api_key=api_key,
            auth_type=auth_type,
            auth_username=auth_username,
            auth_header_name=auth_header_name,
            auth_query_parameter=auth_query_parameter,
            headers=headers,
            health_status=health_status,
            last_health_check_utc=last_health_check_utc,
            last_health_error=last_health_error,
            last_latency_ms=last_latency_ms,
            discovered_context_length=discovered_context_length,
            discovered_context_source=discovered_context_source,
            context_discovered_utc=context_discovered_utc,
            health_history=health_history,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        model_endpoint_input.additional_properties = d
        return model_endpoint_input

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
