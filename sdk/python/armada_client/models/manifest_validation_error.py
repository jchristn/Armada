from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="ManifestValidationError")

_WIRE_NAMES = camel_names(
    "Line",
    "Column",
    "Path",
    "Message",
)


@_attrs_define
class ManifestValidationError:
    """
    Attributes:
        line (int):
        column (int):
        path (str):
        message (str):
    """

    line: int
    column: int
    path: str
    message: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        line = self.line

        column = self.column

        path = self.path

        message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Line": line,
                "Column": column,
                "Path": path,
                "Message": message,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        line = d.pop("Line")

        column = d.pop("Column")

        path = d.pop("Path")

        message = d.pop("Message")

        manifest_validation_error = cls(
            line=line,
            column=column,
            path=path,
            message=message,
        )

        manifest_validation_error.additional_properties = d
        return manifest_validation_error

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
