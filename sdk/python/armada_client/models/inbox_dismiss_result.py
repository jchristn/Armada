from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="InboxDismissResult")

_WIRE_NAMES = camel_names(
    "Dismissed",
    "Kept",
)


@_attrs_define
class InboxDismissResult:
    """
    Attributes:
        dismissed (list[str]):
        kept (list[str]):
    """

    dismissed: list[str]
    kept: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        dismissed = self.dismissed

        kept = self.kept

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Dismissed": dismissed,
                "Kept": kept,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        dismissed = cast(list[str], d.pop("Dismissed"))

        kept = cast(list[str], d.pop("Kept"))

        inbox_dismiss_result = cls(
            dismissed=dismissed,
            kept=kept,
        )

        inbox_dismiss_result.additional_properties = d
        return inbox_dismiss_result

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
