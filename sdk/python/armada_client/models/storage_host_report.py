from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.storage_location import StorageLocation
    from ..models.storage_volume import StorageVolume


T = TypeVar("T", bound="StorageHostReport")

_WIRE_NAMES = camel_names(
    "HostId",
    "Name",
    "MeasuredUtc",
    "IntervalSeconds",
    "Stale",
    "Status",
    "Locations",
    "Volumes",
    "Warnings",
)


@_attrs_define
class StorageHostReport:
    """
    Attributes:
        host_id (str):
        name (str):
        measured_utc (datetime.datetime):
        interval_seconds (int):
        stale (bool):
        status (str):
        locations (list[StorageLocation]):
        volumes (list[StorageVolume]):
        warnings (list[str]):
    """

    host_id: str
    name: str
    measured_utc: datetime.datetime
    interval_seconds: int
    stale: bool
    status: str
    locations: list[StorageLocation]
    volumes: list[StorageVolume]
    warnings: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        host_id = self.host_id

        name = self.name

        measured_utc = utc_text(self.measured_utc)

        interval_seconds = self.interval_seconds

        stale = self.stale

        status = self.status

        locations = []
        for locations_item_data in self.locations:
            locations_item = locations_item_data.to_dict()
            locations.append(locations_item)

        volumes = []
        for volumes_item_data in self.volumes:
            volumes_item = volumes_item_data.to_dict()
            volumes.append(volumes_item)

        warnings = self.warnings

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "HostId": host_id,
                "Name": name,
                "MeasuredUtc": measured_utc,
                "IntervalSeconds": interval_seconds,
                "Stale": stale,
                "Status": status,
                "Locations": locations,
                "Volumes": volumes,
                "Warnings": warnings,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.storage_location import StorageLocation  # noqa: PLC0415
        from ..models.storage_volume import StorageVolume  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        host_id = d.pop("HostId")

        name = d.pop("Name")

        measured_utc = datetime.datetime.fromisoformat(d.pop("MeasuredUtc"))

        interval_seconds = d.pop("IntervalSeconds")

        stale = d.pop("Stale")

        status = d.pop("Status")

        locations = []
        _locations = d.pop("Locations")
        for locations_item_data in _locations:
            locations_item = StorageLocation.from_dict(locations_item_data)

            locations.append(locations_item)

        volumes = []
        _volumes = d.pop("Volumes")
        for volumes_item_data in _volumes:
            volumes_item = StorageVolume.from_dict(volumes_item_data)

            volumes.append(volumes_item)

        warnings = cast(list[str], d.pop("Warnings"))

        storage_host_report = cls(
            host_id=host_id,
            name=name,
            measured_utc=measured_utc,
            interval_seconds=interval_seconds,
            stale=stale,
            status=status,
            locations=locations,
            volumes=volumes,
            warnings=warnings,
        )

        storage_host_report.additional_properties = d
        return storage_host_report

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
