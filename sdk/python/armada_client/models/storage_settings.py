from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="StorageSettings")

_WIRE_NAMES = camel_names(
    "IntervalSeconds",
    "TimeoutSeconds",
    "MaxEntries",
    "LargestFileLimit",
    "HistoryCapacity",
    "MaxLocations",
)


@_attrs_define
class StorageSettings:
    """
    Attributes:
        interval_seconds (int):
        timeout_seconds (int):
        max_entries (int):
        largest_file_limit (int):
        history_capacity (int):
        max_locations (int):
    """

    interval_seconds: int
    timeout_seconds: int
    max_entries: int
    largest_file_limit: int
    history_capacity: int
    max_locations: int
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
        field_dict.update(
            {
                "IntervalSeconds": interval_seconds,
                "TimeoutSeconds": timeout_seconds,
                "MaxEntries": max_entries,
                "LargestFileLimit": largest_file_limit,
                "HistoryCapacity": history_capacity,
                "MaxLocations": max_locations,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        interval_seconds = d.pop("IntervalSeconds")

        timeout_seconds = d.pop("TimeoutSeconds")

        max_entries = d.pop("MaxEntries")

        largest_file_limit = d.pop("LargestFileLimit")

        history_capacity = d.pop("HistoryCapacity")

        max_locations = d.pop("MaxLocations")

        storage_settings = cls(
            interval_seconds=interval_seconds,
            timeout_seconds=timeout_seconds,
            max_entries=max_entries,
            largest_file_limit=largest_file_limit,
            history_capacity=history_capacity,
            max_locations=max_locations,
        )

        storage_settings.additional_properties = d
        return storage_settings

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
