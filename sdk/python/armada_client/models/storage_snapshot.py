from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.storage_database import StorageDatabase
    from ..models.storage_history_point import StorageHistoryPoint
    from ..models.storage_snapshot_retention import StorageSnapshotRetention


T = TypeVar("T", bound="StorageSnapshot")

_WIRE_NAMES = camel_names(
    "Collecting",
    "Database",
    "HostCount",
    "FreshHostCount",
    "ObservedFileBytes",
    "History",
    "Retention",
    "IntervalSeconds",
    "HistoryCapacity",
    "MeasuredUtc",
    "LastError",
)


@_attrs_define
class StorageSnapshot:
    """
    Attributes:
        collecting (bool):
        database (StorageDatabase):
        host_count (int):
        fresh_host_count (int):
        observed_file_bytes (int):
        history (list[StorageHistoryPoint]):
        retention (StorageSnapshotRetention):
        interval_seconds (int):
        history_capacity (int):
        measured_utc (datetime.datetime | None | Unset):
        last_error (None | str | Unset):
    """

    collecting: bool
    database: StorageDatabase
    host_count: int
    fresh_host_count: int
    observed_file_bytes: int
    history: list[StorageHistoryPoint]
    retention: StorageSnapshotRetention
    interval_seconds: int
    history_capacity: int
    measured_utc: datetime.datetime | None | Unset = UNSET
    last_error: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        collecting = self.collecting

        database = self.database.to_dict()

        host_count = self.host_count

        fresh_host_count = self.fresh_host_count

        observed_file_bytes = self.observed_file_bytes

        history = []
        for history_item_data in self.history:
            history_item = history_item_data.to_dict()
            history.append(history_item)

        retention = self.retention.to_dict()

        interval_seconds = self.interval_seconds

        history_capacity = self.history_capacity

        measured_utc: None | str | Unset
        if isinstance(self.measured_utc, Unset):
            measured_utc = UNSET
        elif isinstance(self.measured_utc, datetime.datetime):
            measured_utc = utc_text(self.measured_utc)
        else:
            measured_utc = self.measured_utc

        last_error: None | str | Unset
        if isinstance(self.last_error, Unset):
            last_error = UNSET
        else:
            last_error = self.last_error

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Collecting": collecting,
                "Database": database,
                "HostCount": host_count,
                "FreshHostCount": fresh_host_count,
                "ObservedFileBytes": observed_file_bytes,
                "History": history,
                "Retention": retention,
                "IntervalSeconds": interval_seconds,
                "HistoryCapacity": history_capacity,
            }
        )
        if measured_utc is not UNSET:
            field_dict["MeasuredUtc"] = measured_utc
        if last_error is not UNSET:
            field_dict["LastError"] = last_error

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.storage_database import StorageDatabase  # noqa: PLC0415
        from ..models.storage_history_point import StorageHistoryPoint  # noqa: PLC0415
        from ..models.storage_snapshot_retention import StorageSnapshotRetention  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        collecting = d.pop("Collecting")

        database = StorageDatabase.from_dict(d.pop("Database"))

        host_count = d.pop("HostCount")

        fresh_host_count = d.pop("FreshHostCount")

        observed_file_bytes = d.pop("ObservedFileBytes")

        history = []
        _history = d.pop("History")
        for history_item_data in _history:
            history_item = StorageHistoryPoint.from_dict(history_item_data)

            history.append(history_item)

        retention = StorageSnapshotRetention.from_dict(d.pop("Retention"))

        interval_seconds = d.pop("IntervalSeconds")

        history_capacity = d.pop("HistoryCapacity")

        def _parse_measured_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                measured_utc_type_0 = datetime.datetime.fromisoformat(data)

                return measured_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        measured_utc = _parse_measured_utc(d.pop("MeasuredUtc", UNSET))

        def _parse_last_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_error = _parse_last_error(d.pop("LastError", UNSET))

        storage_snapshot = cls(
            collecting=collecting,
            database=database,
            host_count=host_count,
            fresh_host_count=fresh_host_count,
            observed_file_bytes=observed_file_bytes,
            history=history,
            retention=retention,
            interval_seconds=interval_seconds,
            history_capacity=history_capacity,
            measured_utc=measured_utc,
            last_error=last_error,
        )

        storage_snapshot.additional_properties = d
        return storage_snapshot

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
