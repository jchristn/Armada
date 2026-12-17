from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.dependency_drift_enum import DependencyDriftEnum
from ..models.vulnerability_severity_enum import VulnerabilitySeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselDependency")

_WIRE_NAMES = camel_names(
    "Id",
    "VesselId",
    "Ecosystem",
    "PackageName",
    "Drift",
    "IsVulnerable",
    "Severity",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "ProjectPath",
    "CurrentVersion",
    "LatestVersion",
    "AdvisoryUrl",
)


@_attrs_define
class VesselDependency:
    """
    Attributes:
        id (str):
        vessel_id (str):
        ecosystem (str):
        package_name (str):
        drift (DependencyDriftEnum):
        is_vulnerable (bool):
        severity (VulnerabilitySeverityEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        project_path (None | str | Unset):
        current_version (None | str | Unset):
        latest_version (None | str | Unset):
        advisory_url (None | str | Unset):
    """

    id: str
    vessel_id: str
    ecosystem: str
    package_name: str
    drift: DependencyDriftEnum
    is_vulnerable: bool
    severity: VulnerabilitySeverityEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    project_path: None | str | Unset = UNSET
    current_version: None | str | Unset = UNSET
    latest_version: None | str | Unset = UNSET
    advisory_url: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        vessel_id = self.vessel_id

        ecosystem = self.ecosystem

        package_name = self.package_name

        drift = self.drift.value

        is_vulnerable = self.is_vulnerable

        severity = self.severity.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        project_path: None | str | Unset
        if isinstance(self.project_path, Unset):
            project_path = UNSET
        else:
            project_path = self.project_path

        current_version: None | str | Unset
        if isinstance(self.current_version, Unset):
            current_version = UNSET
        else:
            current_version = self.current_version

        latest_version: None | str | Unset
        if isinstance(self.latest_version, Unset):
            latest_version = UNSET
        else:
            latest_version = self.latest_version

        advisory_url: None | str | Unset
        if isinstance(self.advisory_url, Unset):
            advisory_url = UNSET
        else:
            advisory_url = self.advisory_url

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "VesselId": vessel_id,
                "Ecosystem": ecosystem,
                "PackageName": package_name,
                "Drift": drift,
                "IsVulnerable": is_vulnerable,
                "Severity": severity,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if project_path is not UNSET:
            field_dict["ProjectPath"] = project_path
        if current_version is not UNSET:
            field_dict["CurrentVersion"] = current_version
        if latest_version is not UNSET:
            field_dict["LatestVersion"] = latest_version
        if advisory_url is not UNSET:
            field_dict["AdvisoryUrl"] = advisory_url

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        vessel_id = d.pop("VesselId")

        ecosystem = d.pop("Ecosystem")

        package_name = d.pop("PackageName")

        drift = DependencyDriftEnum(d.pop("Drift"))

        is_vulnerable = d.pop("IsVulnerable")

        severity = VulnerabilitySeverityEnum(d.pop("Severity"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_project_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        project_path = _parse_project_path(d.pop("ProjectPath", UNSET))

        def _parse_current_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_version = _parse_current_version(d.pop("CurrentVersion", UNSET))

        def _parse_latest_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        latest_version = _parse_latest_version(d.pop("LatestVersion", UNSET))

        def _parse_advisory_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        advisory_url = _parse_advisory_url(d.pop("AdvisoryUrl", UNSET))

        vessel_dependency = cls(
            id=id,
            vessel_id=vessel_id,
            ecosystem=ecosystem,
            package_name=package_name,
            drift=drift,
            is_vulnerable=is_vulnerable,
            severity=severity,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            project_path=project_path,
            current_version=current_version,
            latest_version=latest_version,
            advisory_url=advisory_url,
        )

        vessel_dependency.additional_properties = d
        return vessel_dependency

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
