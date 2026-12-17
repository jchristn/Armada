from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselCleanupInventory")

_WIRE_NAMES = camel_names(
    "VesselId",
    "VesselName",
    "ScannedUtc",
    "ResourceCount",
    "SafeCount",
    "InUseCount",
    "UnknownCount",
    "SafeMeasuredBytes",
    "SafeUnmeasuredCount",
)


@_attrs_define
class VesselCleanupInventory:
    """
    Attributes:
        vessel_id (str):
        vessel_name (str):
        scanned_utc (datetime.datetime):
        resource_count (int):
        safe_count (int):
        in_use_count (int):
        unknown_count (int):
        safe_measured_bytes (int):
        safe_unmeasured_count (int):
    """

    vessel_id: str
    vessel_name: str
    scanned_utc: datetime.datetime
    resource_count: int
    safe_count: int
    in_use_count: int
    unknown_count: int
    safe_measured_bytes: int
    safe_unmeasured_count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        vessel_name = self.vessel_name

        scanned_utc = utc_text(self.scanned_utc)

        resource_count = self.resource_count

        safe_count = self.safe_count

        in_use_count = self.in_use_count

        unknown_count = self.unknown_count

        safe_measured_bytes = self.safe_measured_bytes

        safe_unmeasured_count = self.safe_unmeasured_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "VesselName": vessel_name,
                "ScannedUtc": scanned_utc,
                "ResourceCount": resource_count,
                "SafeCount": safe_count,
                "InUseCount": in_use_count,
                "UnknownCount": unknown_count,
                "SafeMeasuredBytes": safe_measured_bytes,
                "SafeUnmeasuredCount": safe_unmeasured_count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        vessel_name = d.pop("VesselName")

        scanned_utc = datetime.datetime.fromisoformat(d.pop("ScannedUtc"))

        resource_count = d.pop("ResourceCount")

        safe_count = d.pop("SafeCount")

        in_use_count = d.pop("InUseCount")

        unknown_count = d.pop("UnknownCount")

        safe_measured_bytes = d.pop("SafeMeasuredBytes")

        safe_unmeasured_count = d.pop("SafeUnmeasuredCount")

        vessel_cleanup_inventory = cls(
            vessel_id=vessel_id,
            vessel_name=vessel_name,
            scanned_utc=scanned_utc,
            resource_count=resource_count,
            safe_count=safe_count,
            in_use_count=in_use_count,
            unknown_count=unknown_count,
            safe_measured_bytes=safe_measured_bytes,
            safe_unmeasured_count=safe_unmeasured_count,
        )

        vessel_cleanup_inventory.additional_properties = d
        return vessel_cleanup_inventory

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
