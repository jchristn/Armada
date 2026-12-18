from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.manifest_checklist_kind_enum import ManifestChecklistKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ManifestChecklistItem")

_WIRE_NAMES = camel_names(
    "Order",
    "Kind",
    "Text",
    "Employees",
    "Command",
)


@_attrs_define
class ManifestChecklistItem:
    """
    Attributes:
        order (int):
        kind (ManifestChecklistKindEnum):
        text (str):
        employees (list[str]):
        command (None | str | Unset):
    """

    order: int
    kind: ManifestChecklistKindEnum
    text: str
    employees: list[str]
    command: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        order = self.order

        kind = self.kind.value

        text = self.text

        employees = self.employees

        command: None | str | Unset
        if isinstance(self.command, Unset):
            command = UNSET
        else:
            command = self.command

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Order": order,
                "Kind": kind,
                "Text": text,
                "Employees": employees,
            }
        )
        if command is not UNSET:
            field_dict["Command"] = command

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        order = d.pop("Order")

        kind = ManifestChecklistKindEnum(d.pop("Kind"))

        text = d.pop("Text")

        employees = cast(list[str], d.pop("Employees"))

        def _parse_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command = _parse_command(d.pop("Command", UNSET))

        manifest_checklist_item = cls(
            order=order,
            kind=kind,
            text=text,
            employees=employees,
            command=command,
        )

        manifest_checklist_item.additional_properties = d
        return manifest_checklist_item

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
