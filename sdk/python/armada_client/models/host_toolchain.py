from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="HostToolchain")

_WIRE_NAMES = camel_names(
    "HostId",
    "HostName",
    "Tool",
    "Available",
    "ProbedUtc",
    "TenantId",
    "Version",
    "Message",
)


@_attrs_define
class HostToolchain:
    """
    Attributes:
        host_id (str):
        host_name (str):
        tool (str):
        available (bool):
        probed_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        version (None | str | Unset):
        message (None | str | Unset):
    """

    host_id: str
    host_name: str
    tool: str
    available: bool
    probed_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    version: None | str | Unset = UNSET
    message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        host_id = self.host_id

        host_name = self.host_name

        tool = self.tool

        available = self.available

        probed_utc = utc_text(self.probed_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        version: None | str | Unset
        if isinstance(self.version, Unset):
            version = UNSET
        else:
            version = self.version

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "HostId": host_id,
                "HostName": host_name,
                "Tool": tool,
                "Available": available,
                "ProbedUtc": probed_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if version is not UNSET:
            field_dict["Version"] = version
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        host_id = d.pop("HostId")

        host_name = d.pop("HostName")

        tool = d.pop("Tool")

        available = d.pop("Available")

        probed_utc = datetime.datetime.fromisoformat(d.pop("ProbedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        version = _parse_version(d.pop("Version", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        host_toolchain = cls(
            host_id=host_id,
            host_name=host_name,
            tool=tool,
            available=available,
            probed_utc=probed_utc,
            tenant_id=tenant_id,
            version=version,
            message=message,
        )

        host_toolchain.additional_properties = d
        return host_toolchain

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
