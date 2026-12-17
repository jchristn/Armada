from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StorageVolume")

_WIRE_NAMES = camel_names(
    "Path",
    "Status",
    "TotalBytes",
    "AvailableBytes",
)


@_attrs_define
class StorageVolume:
    """
    Attributes:
        path (str):
        status (str):
        total_bytes (int | None | Unset):
        available_bytes (int | None | Unset):
    """

    path: str
    status: str
    total_bytes: int | None | Unset = UNSET
    available_bytes: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        path = self.path

        status = self.status

        total_bytes: int | None | Unset
        if isinstance(self.total_bytes, Unset):
            total_bytes = UNSET
        else:
            total_bytes = self.total_bytes

        available_bytes: int | None | Unset
        if isinstance(self.available_bytes, Unset):
            available_bytes = UNSET
        else:
            available_bytes = self.available_bytes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Path": path,
                "Status": status,
            }
        )
        if total_bytes is not UNSET:
            field_dict["TotalBytes"] = total_bytes
        if available_bytes is not UNSET:
            field_dict["AvailableBytes"] = available_bytes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        path = d.pop("Path")

        status = d.pop("Status")

        def _parse_total_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        total_bytes = _parse_total_bytes(d.pop("TotalBytes", UNSET))

        def _parse_available_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        available_bytes = _parse_available_bytes(d.pop("AvailableBytes", UNSET))

        storage_volume = cls(
            path=path,
            status=status,
            total_bytes=total_bytes,
            available_bytes=available_bytes,
        )

        storage_volume.additional_properties = d
        return storage_volume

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
