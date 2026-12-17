from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="StorageFile")

_WIRE_NAMES = camel_names(
    "Path",
    "Bytes",
    "LastWriteUtc",
)


@_attrs_define
class StorageFile:
    """
    Attributes:
        path (str):
        bytes_ (int):
        last_write_utc (datetime.datetime):
    """

    path: str
    bytes_: int
    last_write_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        path = self.path

        bytes_ = self.bytes_

        last_write_utc = utc_text(self.last_write_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Path": path,
                "Bytes": bytes_,
                "LastWriteUtc": last_write_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        path = d.pop("Path")

        bytes_ = d.pop("Bytes")

        last_write_utc = datetime.datetime.fromisoformat(d.pop("LastWriteUtc"))

        storage_file = cls(
            path=path,
            bytes_=bytes_,
            last_write_utc=last_write_utc,
        )

        storage_file.additional_properties = d
        return storage_file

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
