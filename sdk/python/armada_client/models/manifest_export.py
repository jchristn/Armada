from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="ManifestExport")

_WIRE_NAMES = camel_names(
    "ApiVersion",
    "Text",
    "EmployeeCount",
    "Notes",
)


@_attrs_define
class ManifestExport:
    """
    Attributes:
        api_version (str):
        text (str):
        employee_count (int):
        notes (list[str]):
    """

    api_version: str
    text: str
    employee_count: int
    notes: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        api_version = self.api_version

        text = self.text

        employee_count = self.employee_count

        notes = self.notes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ApiVersion": api_version,
                "Text": text,
                "EmployeeCount": employee_count,
                "Notes": notes,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        api_version = d.pop("ApiVersion")

        text = d.pop("Text")

        employee_count = d.pop("EmployeeCount")

        notes = cast(list[str], d.pop("Notes"))

        manifest_export = cls(
            api_version=api_version,
            text=text,
            employee_count=employee_count,
            notes=notes,
        )

        manifest_export.additional_properties = d
        return manifest_export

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
