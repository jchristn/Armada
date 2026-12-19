from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.package_ecosystem_enum import PackageEcosystemEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="FleetDependency")

_WIRE_NAMES = camel_names(
    "TenantId",
    "VesselId",
    "Ecosystem",
    "PackageName",
    "ManifestPath",
    "InCycle",
    "ScannedUtc",
    "VesselName",
    "VersionSpec",
    "PublisherVesselId",
    "PublisherVesselName",
)


@_attrs_define
class FleetDependency:
    """
    Attributes:
        tenant_id (str):
        vessel_id (str):
        ecosystem (PackageEcosystemEnum):
        package_name (str):
        manifest_path (str):
        in_cycle (bool):
        scanned_utc (datetime.datetime):
        vessel_name (None | str | Unset):
        version_spec (None | str | Unset):
        publisher_vessel_id (None | str | Unset):
        publisher_vessel_name (None | str | Unset):
    """

    tenant_id: str
    vessel_id: str
    ecosystem: PackageEcosystemEnum
    package_name: str
    manifest_path: str
    in_cycle: bool
    scanned_utc: datetime.datetime
    vessel_name: None | str | Unset = UNSET
    version_spec: None | str | Unset = UNSET
    publisher_vessel_id: None | str | Unset = UNSET
    publisher_vessel_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id = self.tenant_id

        vessel_id = self.vessel_id

        ecosystem = self.ecosystem.value

        package_name = self.package_name

        manifest_path = self.manifest_path

        in_cycle = self.in_cycle

        scanned_utc = utc_text(self.scanned_utc)

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        version_spec: None | str | Unset
        if isinstance(self.version_spec, Unset):
            version_spec = UNSET
        else:
            version_spec = self.version_spec

        publisher_vessel_id: None | str | Unset
        if isinstance(self.publisher_vessel_id, Unset):
            publisher_vessel_id = UNSET
        else:
            publisher_vessel_id = self.publisher_vessel_id

        publisher_vessel_name: None | str | Unset
        if isinstance(self.publisher_vessel_name, Unset):
            publisher_vessel_name = UNSET
        else:
            publisher_vessel_name = self.publisher_vessel_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TenantId": tenant_id,
                "VesselId": vessel_id,
                "Ecosystem": ecosystem,
                "PackageName": package_name,
                "ManifestPath": manifest_path,
                "InCycle": in_cycle,
                "ScannedUtc": scanned_utc,
            }
        )
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if version_spec is not UNSET:
            field_dict["VersionSpec"] = version_spec
        if publisher_vessel_id is not UNSET:
            field_dict["PublisherVesselId"] = publisher_vessel_id
        if publisher_vessel_name is not UNSET:
            field_dict["PublisherVesselName"] = publisher_vessel_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tenant_id = d.pop("TenantId")

        vessel_id = d.pop("VesselId")

        ecosystem = PackageEcosystemEnum(d.pop("Ecosystem"))

        package_name = d.pop("PackageName")

        manifest_path = d.pop("ManifestPath")

        in_cycle = d.pop("InCycle")

        scanned_utc = datetime.datetime.fromisoformat(d.pop("ScannedUtc"))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_version_spec(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        version_spec = _parse_version_spec(d.pop("VersionSpec", UNSET))

        def _parse_publisher_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        publisher_vessel_id = _parse_publisher_vessel_id(d.pop("PublisherVesselId", UNSET))

        def _parse_publisher_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        publisher_vessel_name = _parse_publisher_vessel_name(d.pop("PublisherVesselName", UNSET))

        fleet_dependency = cls(
            tenant_id=tenant_id,
            vessel_id=vessel_id,
            ecosystem=ecosystem,
            package_name=package_name,
            manifest_path=manifest_path,
            in_cycle=in_cycle,
            scanned_utc=scanned_utc,
            vessel_name=vessel_name,
            version_spec=version_spec,
            publisher_vessel_id=publisher_vessel_id,
            publisher_vessel_name=publisher_vessel_name,
        )

        fleet_dependency.additional_properties = d
        return fleet_dependency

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
