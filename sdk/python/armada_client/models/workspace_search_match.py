from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="WorkspaceSearchMatch")

_WIRE_NAMES = camel_names(
    "Path",
    "LineNumber",
    "Preview",
)


@_attrs_define
class WorkspaceSearchMatch:
    """
    Attributes:
        path (str):
        line_number (int):
        preview (str):
    """

    path: str
    line_number: int
    preview: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        path = self.path

        line_number = self.line_number

        preview = self.preview

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Path": path,
                "LineNumber": line_number,
                "Preview": preview,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        path = d.pop("Path")

        line_number = d.pop("LineNumber")

        preview = d.pop("Preview")

        workspace_search_match = cls(
            path=path,
            line_number=line_number,
            preview=preview,
        )

        workspace_search_match.additional_properties = d
        return workspace_search_match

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
