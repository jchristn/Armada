from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxDirectoryCount")

_WIRE_NAMES = camel_names(
    "Directory",
    "Depth",
    "FileCount",
)


@_attrs_define
class BlackBoxDirectoryCount:
    """
    Attributes:
        directory (str):
        depth (int):
        file_count (int):
    """

    directory: str
    depth: int
    file_count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        directory = self.directory

        depth = self.depth

        file_count = self.file_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Directory": directory,
                "Depth": depth,
                "FileCount": file_count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        directory = d.pop("Directory")

        depth = d.pop("Depth")

        file_count = d.pop("FileCount")

        black_box_directory_count = cls(
            directory=directory,
            depth=depth,
            file_count=file_count,
        )

        black_box_directory_count.additional_properties = d
        return black_box_directory_count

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
