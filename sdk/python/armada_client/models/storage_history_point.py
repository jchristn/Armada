from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.storage_history_point_categories import StorageHistoryPointCategories
    from ..models.storage_history_point_hosts import StorageHistoryPointHosts
    from ..models.storage_history_point_tables import StorageHistoryPointTables


T = TypeVar("T", bound="StorageHistoryPoint")

_WIRE_NAMES = camel_names(
    "MeasuredUtc",
    "ObservedFileBytes",
    "Categories",
    "Hosts",
    "Tables",
    "DatabaseBytes",
)


@_attrs_define
class StorageHistoryPoint:
    """
    Attributes:
        measured_utc (datetime.datetime):
        observed_file_bytes (int):
        categories (StorageHistoryPointCategories):
        hosts (StorageHistoryPointHosts):
        tables (StorageHistoryPointTables):
        database_bytes (int | None | Unset):
    """

    measured_utc: datetime.datetime
    observed_file_bytes: int
    categories: StorageHistoryPointCategories
    hosts: StorageHistoryPointHosts
    tables: StorageHistoryPointTables
    database_bytes: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        measured_utc = utc_text(self.measured_utc)

        observed_file_bytes = self.observed_file_bytes

        categories = self.categories.to_dict()

        hosts = self.hosts.to_dict()

        tables = self.tables.to_dict()

        database_bytes: int | None | Unset
        if isinstance(self.database_bytes, Unset):
            database_bytes = UNSET
        else:
            database_bytes = self.database_bytes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MeasuredUtc": measured_utc,
                "ObservedFileBytes": observed_file_bytes,
                "Categories": categories,
                "Hosts": hosts,
                "Tables": tables,
            }
        )
        if database_bytes is not UNSET:
            field_dict["DatabaseBytes"] = database_bytes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.storage_history_point_categories import StorageHistoryPointCategories  # noqa: PLC0415
        from ..models.storage_history_point_hosts import StorageHistoryPointHosts  # noqa: PLC0415
        from ..models.storage_history_point_tables import StorageHistoryPointTables  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        measured_utc = datetime.datetime.fromisoformat(d.pop("MeasuredUtc"))

        observed_file_bytes = d.pop("ObservedFileBytes")

        categories = StorageHistoryPointCategories.from_dict(d.pop("Categories"))

        hosts = StorageHistoryPointHosts.from_dict(d.pop("Hosts"))

        tables = StorageHistoryPointTables.from_dict(d.pop("Tables"))

        def _parse_database_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        database_bytes = _parse_database_bytes(d.pop("DatabaseBytes", UNSET))

        storage_history_point = cls(
            measured_utc=measured_utc,
            observed_file_bytes=observed_file_bytes,
            categories=categories,
            hosts=hosts,
            tables=tables,
            database_bytes=database_bytes,
        )

        storage_history_point.additional_properties = d
        return storage_history_point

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
