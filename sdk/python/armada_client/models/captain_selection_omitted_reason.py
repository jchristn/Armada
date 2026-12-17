from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="CaptainSelectionOmittedReason")

_WIRE_NAMES = camel_names(
    "ReasonCode",
    "Count",
)


@_attrs_define
class CaptainSelectionOmittedReason:
    """
    Attributes:
        reason_code (str):
        count (int):
    """

    reason_code: str
    count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        reason_code = self.reason_code

        count = self.count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ReasonCode": reason_code,
                "Count": count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        reason_code = d.pop("ReasonCode")

        count = d.pop("Count")

        captain_selection_omitted_reason = cls(
            reason_code=reason_code,
            count=count,
        )

        captain_selection_omitted_reason.additional_properties = d
        return captain_selection_omitted_reason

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
