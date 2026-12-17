from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxNfsSettingsInput")

_WIRE_NAMES = camel_names(
    "Hostname",
    "ExportPath",
    "Version",
    "Port",
    "MountPort",
    "UserId",
    "GroupId",
)


@_attrs_define
class BlackBoxNfsSettingsInput:
    """
    Attributes:
        hostname (None | str | Unset):
        export_path (None | str | Unset):
        version (int | Unset):
        port (int | None | Unset):
        mount_port (int | None | Unset):
        user_id (int | Unset):
        group_id (int | Unset):
    """

    hostname: None | str | Unset = UNSET
    export_path: None | str | Unset = UNSET
    version: int | Unset = UNSET
    port: int | None | Unset = UNSET
    mount_port: int | None | Unset = UNSET
    user_id: int | Unset = UNSET
    group_id: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        hostname: None | str | Unset
        if isinstance(self.hostname, Unset):
            hostname = UNSET
        else:
            hostname = self.hostname

        export_path: None | str | Unset
        if isinstance(self.export_path, Unset):
            export_path = UNSET
        else:
            export_path = self.export_path

        version = self.version

        port: int | None | Unset
        if isinstance(self.port, Unset):
            port = UNSET
        else:
            port = self.port

        mount_port: int | None | Unset
        if isinstance(self.mount_port, Unset):
            mount_port = UNSET
        else:
            mount_port = self.mount_port

        user_id = self.user_id

        group_id = self.group_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if hostname is not UNSET:
            field_dict["Hostname"] = hostname
        if export_path is not UNSET:
            field_dict["ExportPath"] = export_path
        if version is not UNSET:
            field_dict["Version"] = version
        if port is not UNSET:
            field_dict["Port"] = port
        if mount_port is not UNSET:
            field_dict["MountPort"] = mount_port
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if group_id is not UNSET:
            field_dict["GroupId"] = group_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_hostname(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        hostname = _parse_hostname(d.pop("Hostname", UNSET))

        def _parse_export_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        export_path = _parse_export_path(d.pop("ExportPath", UNSET))

        version = d.pop("Version", UNSET)

        def _parse_port(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        port = _parse_port(d.pop("Port", UNSET))

        def _parse_mount_port(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        mount_port = _parse_mount_port(d.pop("MountPort", UNSET))

        user_id = d.pop("UserId", UNSET)

        group_id = d.pop("GroupId", UNSET)

        black_box_nfs_settings_input = cls(
            hostname=hostname,
            export_path=export_path,
            version=version,
            port=port,
            mount_port=mount_port,
            user_id=user_id,
            group_id=group_id,
        )

        black_box_nfs_settings_input.additional_properties = d
        return black_box_nfs_settings_input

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
