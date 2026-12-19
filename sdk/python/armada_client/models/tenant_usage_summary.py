from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="TenantUsageSummary")

_WIRE_NAMES = camel_names(
    "TenantId",
    "FromUtc",
    "ToUtc",
    "Users",
    "Captains",
    "Harbors",
    "HarborsConnected",
    "Vessels",
    "Fleets",
    "Employees",
    "Executives",
    "MissionsTotal",
    "MissionsInRange",
    "VoyagesTotal",
    "VoyagesInRange",
    "InputTokensInRange",
    "OutputTokensInRange",
    "ArtifactStorageBytes",
    "ScratchStorageBytes",
    "ToolServers",
    "Secrets",
    "Registries",
    "ReleasesInRange",
    "WakesInRange",
    "A2ATasksInRange",
)


@_attrs_define
class TenantUsageSummary:
    """
    Attributes:
        tenant_id (str):
        from_utc (datetime.datetime):
        to_utc (datetime.datetime):
        users (int):
        captains (int):
        harbors (int):
        harbors_connected (int):
        vessels (int):
        fleets (int):
        employees (int):
        executives (int):
        missions_total (int):
        missions_in_range (int):
        voyages_total (int):
        voyages_in_range (int):
        input_tokens_in_range (int):
        output_tokens_in_range (int):
        artifact_storage_bytes (int):
        scratch_storage_bytes (int):
        tool_servers (int):
        secrets (int):
        registries (int):
        releases_in_range (int):
        wakes_in_range (int):
        a2a_tasks_in_range (int):
    """

    tenant_id: str
    from_utc: datetime.datetime
    to_utc: datetime.datetime
    users: int
    captains: int
    harbors: int
    harbors_connected: int
    vessels: int
    fleets: int
    employees: int
    executives: int
    missions_total: int
    missions_in_range: int
    voyages_total: int
    voyages_in_range: int
    input_tokens_in_range: int
    output_tokens_in_range: int
    artifact_storage_bytes: int
    scratch_storage_bytes: int
    tool_servers: int
    secrets: int
    registries: int
    releases_in_range: int
    wakes_in_range: int
    a2a_tasks_in_range: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id = self.tenant_id

        from_utc = utc_text(self.from_utc)

        to_utc = utc_text(self.to_utc)

        users = self.users

        captains = self.captains

        harbors = self.harbors

        harbors_connected = self.harbors_connected

        vessels = self.vessels

        fleets = self.fleets

        employees = self.employees

        executives = self.executives

        missions_total = self.missions_total

        missions_in_range = self.missions_in_range

        voyages_total = self.voyages_total

        voyages_in_range = self.voyages_in_range

        input_tokens_in_range = self.input_tokens_in_range

        output_tokens_in_range = self.output_tokens_in_range

        artifact_storage_bytes = self.artifact_storage_bytes

        scratch_storage_bytes = self.scratch_storage_bytes

        tool_servers = self.tool_servers

        secrets = self.secrets

        registries = self.registries

        releases_in_range = self.releases_in_range

        wakes_in_range = self.wakes_in_range

        a2a_tasks_in_range = self.a2a_tasks_in_range

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TenantId": tenant_id,
                "FromUtc": from_utc,
                "ToUtc": to_utc,
                "Users": users,
                "Captains": captains,
                "Harbors": harbors,
                "HarborsConnected": harbors_connected,
                "Vessels": vessels,
                "Fleets": fleets,
                "Employees": employees,
                "Executives": executives,
                "MissionsTotal": missions_total,
                "MissionsInRange": missions_in_range,
                "VoyagesTotal": voyages_total,
                "VoyagesInRange": voyages_in_range,
                "InputTokensInRange": input_tokens_in_range,
                "OutputTokensInRange": output_tokens_in_range,
                "ArtifactStorageBytes": artifact_storage_bytes,
                "ScratchStorageBytes": scratch_storage_bytes,
                "ToolServers": tool_servers,
                "Secrets": secrets,
                "Registries": registries,
                "ReleasesInRange": releases_in_range,
                "WakesInRange": wakes_in_range,
                "A2ATasksInRange": a2a_tasks_in_range,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tenant_id = d.pop("TenantId")

        from_utc = datetime.datetime.fromisoformat(d.pop("FromUtc"))

        to_utc = datetime.datetime.fromisoformat(d.pop("ToUtc"))

        users = d.pop("Users")

        captains = d.pop("Captains")

        harbors = d.pop("Harbors")

        harbors_connected = d.pop("HarborsConnected")

        vessels = d.pop("Vessels")

        fleets = d.pop("Fleets")

        employees = d.pop("Employees")

        executives = d.pop("Executives")

        missions_total = d.pop("MissionsTotal")

        missions_in_range = d.pop("MissionsInRange")

        voyages_total = d.pop("VoyagesTotal")

        voyages_in_range = d.pop("VoyagesInRange")

        input_tokens_in_range = d.pop("InputTokensInRange")

        output_tokens_in_range = d.pop("OutputTokensInRange")

        artifact_storage_bytes = d.pop("ArtifactStorageBytes")

        scratch_storage_bytes = d.pop("ScratchStorageBytes")

        tool_servers = d.pop("ToolServers")

        secrets = d.pop("Secrets")

        registries = d.pop("Registries")

        releases_in_range = d.pop("ReleasesInRange")

        wakes_in_range = d.pop("WakesInRange")

        a2a_tasks_in_range = d.pop("A2ATasksInRange")

        tenant_usage_summary = cls(
            tenant_id=tenant_id,
            from_utc=from_utc,
            to_utc=to_utc,
            users=users,
            captains=captains,
            harbors=harbors,
            harbors_connected=harbors_connected,
            vessels=vessels,
            fleets=fleets,
            employees=employees,
            executives=executives,
            missions_total=missions_total,
            missions_in_range=missions_in_range,
            voyages_total=voyages_total,
            voyages_in_range=voyages_in_range,
            input_tokens_in_range=input_tokens_in_range,
            output_tokens_in_range=output_tokens_in_range,
            artifact_storage_bytes=artifact_storage_bytes,
            scratch_storage_bytes=scratch_storage_bytes,
            tool_servers=tool_servers,
            secrets=secrets,
            registries=registries,
            releases_in_range=releases_in_range,
            wakes_in_range=wakes_in_range,
            a2a_tasks_in_range=a2a_tasks_in_range,
        )

        tenant_usage_summary.additional_properties = d
        return tenant_usage_summary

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
