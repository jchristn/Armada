from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.storage_table import StorageTable


T = TypeVar("T", bound="StorageDatabase")

_WIRE_NAMES = camel_names(
    "Provider",
    "MeasuredUtc",
    "Status",
    "Tables",
    "Warnings",
    "AllocatedBytes",
    "UnusedBytes",
)


@_attrs_define
class StorageDatabase:
    """
    Attributes:
        provider (str):
        measured_utc (datetime.datetime):
        status (str):
        tables (list[StorageTable]):
        warnings (list[str]):
        allocated_bytes (int | None | Unset):
        unused_bytes (int | None | Unset):
    """

    provider: str
    measured_utc: datetime.datetime
    status: str
    tables: list[StorageTable]
    warnings: list[str]
    allocated_bytes: int | None | Unset = UNSET
    unused_bytes: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        provider = self.provider

        measured_utc = utc_text(self.measured_utc)

        status = self.status

        tables = []
        for tables_item_data in self.tables:
            tables_item = tables_item_data.to_dict()
            tables.append(tables_item)

        warnings = self.warnings

        allocated_bytes: int | None | Unset
        if isinstance(self.allocated_bytes, Unset):
            allocated_bytes = UNSET
        else:
            allocated_bytes = self.allocated_bytes

        unused_bytes: int | None | Unset
        if isinstance(self.unused_bytes, Unset):
            unused_bytes = UNSET
        else:
            unused_bytes = self.unused_bytes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Provider": provider,
                "MeasuredUtc": measured_utc,
                "Status": status,
                "Tables": tables,
                "Warnings": warnings,
            }
        )
        if allocated_bytes is not UNSET:
            field_dict["AllocatedBytes"] = allocated_bytes
        if unused_bytes is not UNSET:
            field_dict["UnusedBytes"] = unused_bytes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.storage_table import StorageTable  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        provider = d.pop("Provider")

        measured_utc = datetime.datetime.fromisoformat(d.pop("MeasuredUtc"))

        status = d.pop("Status")

        tables = []
        _tables = d.pop("Tables")
        for tables_item_data in _tables:
            tables_item = StorageTable.from_dict(tables_item_data)

            tables.append(tables_item)

        warnings = cast(list[str], d.pop("Warnings"))

        def _parse_allocated_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        allocated_bytes = _parse_allocated_bytes(d.pop("AllocatedBytes", UNSET))

        def _parse_unused_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        unused_bytes = _parse_unused_bytes(d.pop("UnusedBytes", UNSET))

        storage_database = cls(
            provider=provider,
            measured_utc=measured_utc,
            status=status,
            tables=tables,
            warnings=warnings,
            allocated_bytes=allocated_bytes,
            unused_bytes=unused_bytes,
        )

        storage_database.additional_properties = d
        return storage_database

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
