from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StorageSettingsInput")

_WIRE_NAMES = camel_names(
    "IntervalSeconds",
    "TimeoutSeconds",
    "MaxEntries",
    "LargestFileLimit",
    "HistoryCapacity",
    "MaxLocations",
)


@_attrs_define
class StorageSettingsInput:
    """
    Attributes:
        interval_seconds (int | Unset):
        timeout_seconds (int | Unset):
        max_entries (int | Unset):
        largest_file_limit (int | Unset):
        history_capacity (int | Unset):
        max_locations (int | Unset):
    """

    interval_seconds: int | Unset = UNSET
    timeout_seconds: int | Unset = UNSET
    max_entries: int | Unset = UNSET
    largest_file_limit: int | Unset = UNSET
    history_capacity: int | Unset = UNSET
    max_locations: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        interval_seconds = self.interval_seconds

        timeout_seconds = self.timeout_seconds

        max_entries = self.max_entries

        largest_file_limit = self.largest_file_limit

        history_capacity = self.history_capacity

        max_locations = self.max_locations

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if interval_seconds is not UNSET:
            field_dict["IntervalSeconds"] = interval_seconds
        if timeout_seconds is not UNSET:
            field_dict["TimeoutSeconds"] = timeout_seconds
        if max_entries is not UNSET:
            field_dict["MaxEntries"] = max_entries
        if largest_file_limit is not UNSET:
            field_dict["LargestFileLimit"] = largest_file_limit
        if history_capacity is not UNSET:
            field_dict["HistoryCapacity"] = history_capacity
        if max_locations is not UNSET:
            field_dict["MaxLocations"] = max_locations

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        interval_seconds = d.pop("IntervalSeconds", UNSET)

        timeout_seconds = d.pop("TimeoutSeconds", UNSET)

        max_entries = d.pop("MaxEntries", UNSET)

        largest_file_limit = d.pop("LargestFileLimit", UNSET)

        history_capacity = d.pop("HistoryCapacity", UNSET)

        max_locations = d.pop("MaxLocations", UNSET)

        storage_settings_input = cls(
            interval_seconds=interval_seconds,
            timeout_seconds=timeout_seconds,
            max_entries=max_entries,
            largest_file_limit=largest_file_limit,
            history_capacity=history_capacity,
            max_locations=max_locations,
        )

        storage_settings_input.additional_properties = d
        return storage_settings_input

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
