from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.harbor_connection_status_enum import HarborConnectionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.harbor_capability_input import HarborCapabilityInput


T = TypeVar("T", bound="HarborInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "Name",
    "Capabilities",
    "ConnectionStatus",
    "MaxConcurrentJobs",
    "Enabled",
    "PublishingHost",
    "ProtocolVersion",
    "OsPlatform",
    "Architecture",
    "LastSeenUtc",
    "LastConnectedUtc",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class HarborInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        name (str | Unset):
        capabilities (list[HarborCapabilityInput] | Unset):
        connection_status (HarborConnectionStatusEnum | Unset):
        max_concurrent_jobs (int | Unset):
        enabled (bool | Unset):
        publishing_host (bool | Unset):
        protocol_version (None | str | Unset):
        os_platform (None | str | Unset):
        architecture (None | str | Unset):
        last_seen_utc (datetime.datetime | None | Unset):
        last_connected_utc (datetime.datetime | None | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    name: str | Unset = UNSET
    capabilities: list[HarborCapabilityInput] | Unset = UNSET
    connection_status: HarborConnectionStatusEnum | Unset = UNSET
    max_concurrent_jobs: int | Unset = UNSET
    enabled: bool | Unset = UNSET
    publishing_host: bool | Unset = UNSET
    protocol_version: None | str | Unset = UNSET
    os_platform: None | str | Unset = UNSET
    architecture: None | str | Unset = UNSET
    last_seen_utc: datetime.datetime | None | Unset = UNSET
    last_connected_utc: datetime.datetime | None | Unset = UNSET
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

        capabilities: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.capabilities, Unset):
            capabilities = []
            for capabilities_item_data in self.capabilities:
                capabilities_item = capabilities_item_data.to_dict()
                capabilities.append(capabilities_item)

        connection_status: str | Unset = UNSET
        if not isinstance(self.connection_status, Unset):
            connection_status = self.connection_status.value

        max_concurrent_jobs = self.max_concurrent_jobs

        enabled = self.enabled

        publishing_host = self.publishing_host

        protocol_version: None | str | Unset
        if isinstance(self.protocol_version, Unset):
            protocol_version = UNSET
        else:
            protocol_version = self.protocol_version

        os_platform: None | str | Unset
        if isinstance(self.os_platform, Unset):
            os_platform = UNSET
        else:
            os_platform = self.os_platform

        architecture: None | str | Unset
        if isinstance(self.architecture, Unset):
            architecture = UNSET
        else:
            architecture = self.architecture

        last_seen_utc: None | str | Unset
        if isinstance(self.last_seen_utc, Unset):
            last_seen_utc = UNSET
        elif isinstance(self.last_seen_utc, datetime.datetime):
            last_seen_utc = utc_text(self.last_seen_utc)
        else:
            last_seen_utc = self.last_seen_utc

        last_connected_utc: None | str | Unset
        if isinstance(self.last_connected_utc, Unset):
            last_connected_utc = UNSET
        elif isinstance(self.last_connected_utc, datetime.datetime):
            last_connected_utc = utc_text(self.last_connected_utc)
        else:
            last_connected_utc = self.last_connected_utc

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
        if capabilities is not UNSET:
            field_dict["Capabilities"] = capabilities
        if connection_status is not UNSET:
            field_dict["ConnectionStatus"] = connection_status
        if max_concurrent_jobs is not UNSET:
            field_dict["MaxConcurrentJobs"] = max_concurrent_jobs
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if publishing_host is not UNSET:
            field_dict["PublishingHost"] = publishing_host
        if protocol_version is not UNSET:
            field_dict["ProtocolVersion"] = protocol_version
        if os_platform is not UNSET:
            field_dict["OsPlatform"] = os_platform
        if architecture is not UNSET:
            field_dict["Architecture"] = architecture
        if last_seen_utc is not UNSET:
            field_dict["LastSeenUtc"] = last_seen_utc
        if last_connected_utc is not UNSET:
            field_dict["LastConnectedUtc"] = last_connected_utc
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.harbor_capability_input import HarborCapabilityInput  # noqa: PLC0415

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

        _capabilities = d.pop("Capabilities", UNSET)
        capabilities: list[HarborCapabilityInput] | Unset = UNSET
        if _capabilities is not UNSET:
            capabilities = []
            for capabilities_item_data in _capabilities:
                capabilities_item = HarborCapabilityInput.from_dict(capabilities_item_data)

                capabilities.append(capabilities_item)

        _connection_status = d.pop("ConnectionStatus", UNSET)
        connection_status: HarborConnectionStatusEnum | Unset
        if isinstance(_connection_status, Unset):
            connection_status = UNSET
        else:
            connection_status = HarborConnectionStatusEnum(_connection_status)

        max_concurrent_jobs = d.pop("MaxConcurrentJobs", UNSET)

        enabled = d.pop("Enabled", UNSET)

        publishing_host = d.pop("PublishingHost", UNSET)

        def _parse_protocol_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        protocol_version = _parse_protocol_version(d.pop("ProtocolVersion", UNSET))

        def _parse_os_platform(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        os_platform = _parse_os_platform(d.pop("OsPlatform", UNSET))

        def _parse_architecture(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        architecture = _parse_architecture(d.pop("Architecture", UNSET))

        def _parse_last_seen_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_seen_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_seen_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_seen_utc = _parse_last_seen_utc(d.pop("LastSeenUtc", UNSET))

        def _parse_last_connected_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_connected_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_connected_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_connected_utc = _parse_last_connected_utc(d.pop("LastConnectedUtc", UNSET))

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

        harbor_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            name=name,
            capabilities=capabilities,
            connection_status=connection_status,
            max_concurrent_jobs=max_concurrent_jobs,
            enabled=enabled,
            publishing_host=publishing_host,
            protocol_version=protocol_version,
            os_platform=os_platform,
            architecture=architecture,
            last_seen_utc=last_seen_utc,
            last_connected_utc=last_connected_utc,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        harbor_input.additional_properties = d
        return harbor_input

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
