from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="AutoLandDecision")

_WIRE_NAMES = camel_names(
    "Land",
    "HoldReason",
)


@_attrs_define
class AutoLandDecision:
    """
    Attributes:
        land (bool):
        hold_reason (None | str | Unset):
    """

    land: bool
    hold_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        land = self.land

        hold_reason: None | str | Unset
        if isinstance(self.hold_reason, Unset):
            hold_reason = UNSET
        else:
            hold_reason = self.hold_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Land": land,
            }
        )
        if hold_reason is not UNSET:
            field_dict["HoldReason"] = hold_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        land = d.pop("Land")

        def _parse_hold_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        hold_reason = _parse_hold_reason(d.pop("HoldReason", UNSET))

        auto_land_decision = cls(
            land=land,
            hold_reason=hold_reason,
        )

        auto_land_decision.additional_properties = d
        return auto_land_decision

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
