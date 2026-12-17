from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BatteryFileComparison")

_WIRE_NAMES = camel_names(
    "Path",
    "Matched",
    "ExpectedHash",
    "ActualHash",
    "Reason",
)


@_attrs_define
class BatteryFileComparison:
    """
    Attributes:
        path (str):
        matched (bool):
        expected_hash (None | str | Unset):
        actual_hash (None | str | Unset):
        reason (None | str | Unset):
    """

    path: str
    matched: bool
    expected_hash: None | str | Unset = UNSET
    actual_hash: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        path = self.path

        matched = self.matched

        expected_hash: None | str | Unset
        if isinstance(self.expected_hash, Unset):
            expected_hash = UNSET
        else:
            expected_hash = self.expected_hash

        actual_hash: None | str | Unset
        if isinstance(self.actual_hash, Unset):
            actual_hash = UNSET
        else:
            actual_hash = self.actual_hash

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Path": path,
                "Matched": matched,
            }
        )
        if expected_hash is not UNSET:
            field_dict["ExpectedHash"] = expected_hash
        if actual_hash is not UNSET:
            field_dict["ActualHash"] = actual_hash
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        path = d.pop("Path")

        matched = d.pop("Matched")

        def _parse_expected_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        expected_hash = _parse_expected_hash(d.pop("ExpectedHash", UNSET))

        def _parse_actual_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        actual_hash = _parse_actual_hash(d.pop("ActualHash", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        battery_file_comparison = cls(
            path=path,
            matched=matched,
            expected_hash=expected_hash,
            actual_hash=actual_hash,
            reason=reason,
        )

        battery_file_comparison.additional_properties = d
        return battery_file_comparison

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
