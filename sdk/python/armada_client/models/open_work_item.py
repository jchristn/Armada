from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="OpenWorkItem")

_WIRE_NAMES = camel_names(
    "Kind",
    "Id",
    "Title",
    "Status",
)


@_attrs_define
class OpenWorkItem:
    """
    Attributes:
        kind (str):
        id (str):
        title (str):
        status (str):
    """

    kind: str
    id: str
    title: str
    status: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind

        id = self.id

        title = self.title

        status = self.status

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Id": id,
                "Title": title,
                "Status": status,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = d.pop("Kind")

        id = d.pop("Id")

        title = d.pop("Title")

        status = d.pop("Status")

        open_work_item = cls(
            kind=kind,
            id=id,
            title=title,
            status=status,
        )

        open_work_item.additional_properties = d
        return open_work_item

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
