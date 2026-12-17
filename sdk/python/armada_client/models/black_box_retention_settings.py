from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxRetentionSettings")

_WIRE_NAMES = camel_names(
    "RetentionDays",
    "ResolvedRetentionDays",
    "KeepLatestPerMission",
    "MaxEntriesPerVessel",
    "MaxTotalBytes",
    "DeleteWithMission",
    "DeleteWithVessel",
    "GcIntervalMinutes",
    "GcBatchSize",
    "OrphanGraceHours",
)


@_attrs_define
class BlackBoxRetentionSettings:
    """
    Attributes:
        retention_days (int):
        resolved_retention_days (int):
        keep_latest_per_mission (bool):
        max_entries_per_vessel (int):
        max_total_bytes (int):
        delete_with_mission (bool):
        delete_with_vessel (bool):
        gc_interval_minutes (int):
        gc_batch_size (int):
        orphan_grace_hours (int):
    """

    retention_days: int
    resolved_retention_days: int
    keep_latest_per_mission: bool
    max_entries_per_vessel: int
    max_total_bytes: int
    delete_with_mission: bool
    delete_with_vessel: bool
    gc_interval_minutes: int
    gc_batch_size: int
    orphan_grace_hours: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        retention_days = self.retention_days

        resolved_retention_days = self.resolved_retention_days

        keep_latest_per_mission = self.keep_latest_per_mission

        max_entries_per_vessel = self.max_entries_per_vessel

        max_total_bytes = self.max_total_bytes

        delete_with_mission = self.delete_with_mission

        delete_with_vessel = self.delete_with_vessel

        gc_interval_minutes = self.gc_interval_minutes

        gc_batch_size = self.gc_batch_size

        orphan_grace_hours = self.orphan_grace_hours

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RetentionDays": retention_days,
                "ResolvedRetentionDays": resolved_retention_days,
                "KeepLatestPerMission": keep_latest_per_mission,
                "MaxEntriesPerVessel": max_entries_per_vessel,
                "MaxTotalBytes": max_total_bytes,
                "DeleteWithMission": delete_with_mission,
                "DeleteWithVessel": delete_with_vessel,
                "GcIntervalMinutes": gc_interval_minutes,
                "GcBatchSize": gc_batch_size,
                "OrphanGraceHours": orphan_grace_hours,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        retention_days = d.pop("RetentionDays")

        resolved_retention_days = d.pop("ResolvedRetentionDays")

        keep_latest_per_mission = d.pop("KeepLatestPerMission")

        max_entries_per_vessel = d.pop("MaxEntriesPerVessel")

        max_total_bytes = d.pop("MaxTotalBytes")

        delete_with_mission = d.pop("DeleteWithMission")

        delete_with_vessel = d.pop("DeleteWithVessel")

        gc_interval_minutes = d.pop("GcIntervalMinutes")

        gc_batch_size = d.pop("GcBatchSize")

        orphan_grace_hours = d.pop("OrphanGraceHours")

        black_box_retention_settings = cls(
            retention_days=retention_days,
            resolved_retention_days=resolved_retention_days,
            keep_latest_per_mission=keep_latest_per_mission,
            max_entries_per_vessel=max_entries_per_vessel,
            max_total_bytes=max_total_bytes,
            delete_with_mission=delete_with_mission,
            delete_with_vessel=delete_with_vessel,
            gc_interval_minutes=gc_interval_minutes,
            gc_batch_size=gc_batch_size,
            orphan_grace_hours=orphan_grace_hours,
        )

        black_box_retention_settings.additional_properties = d
        return black_box_retention_settings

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
