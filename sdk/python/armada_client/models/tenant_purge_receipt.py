from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.tenant_purge_table_count import TenantPurgeTableCount


T = TypeVar("T", bound="TenantPurgeReceipt")

_WIRE_NAMES = camel_names(
    "TenantId",
    "PurgedUtc",
    "Tables",
    "FilesDeleted",
)


@_attrs_define
class TenantPurgeReceipt:
    """
    Attributes:
        tenant_id (str):
        purged_utc (datetime.datetime):
        tables (list[TenantPurgeTableCount]):
        files_deleted (int):
    """

    tenant_id: str
    purged_utc: datetime.datetime
    tables: list[TenantPurgeTableCount]
    files_deleted: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id = self.tenant_id

        purged_utc = utc_text(self.purged_utc)

        tables = []
        for tables_item_data in self.tables:
            tables_item = tables_item_data.to_dict()
            tables.append(tables_item)

        files_deleted = self.files_deleted

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TenantId": tenant_id,
                "PurgedUtc": purged_utc,
                "Tables": tables,
                "FilesDeleted": files_deleted,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.tenant_purge_table_count import TenantPurgeTableCount  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tenant_id = d.pop("TenantId")

        purged_utc = datetime.datetime.fromisoformat(d.pop("PurgedUtc"))

        tables = []
        _tables = d.pop("Tables")
        for tables_item_data in _tables:
            tables_item = TenantPurgeTableCount.from_dict(tables_item_data)

            tables.append(tables_item)

        files_deleted = d.pop("FilesDeleted")

        tenant_purge_receipt = cls(
            tenant_id=tenant_id,
            purged_utc=purged_utc,
            tables=tables,
            files_deleted=files_deleted,
        )

        tenant_purge_receipt.additional_properties = d
        return tenant_purge_receipt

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
