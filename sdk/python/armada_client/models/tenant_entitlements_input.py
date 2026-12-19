from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="TenantEntitlementsInput")

_WIRE_NAMES = camel_names(
    "TenantId",
    "PlanName",
    "MaxUsers",
    "MaxCaptains",
    "MaxHarbors",
    "MaxVessels",
    "MaxEmployees",
    "MaxExecutives",
    "MaxShadowReplaysPerDay",
    "MaxPeers",
    "MaxPeerTasksPerHour",
    "MaxConcurrentMissions",
    "MaxStandingOrders",
    "MaxWakesPerDay",
    "MaxTriggers",
    "RetentionDays",
    "MaxArtifactStorageBytes",
    "MaxScratchStorageBytes",
    "MaxToolServers",
    "FindingRetentionDays",
    "MessageRetentionDays",
    "MaxSecrets",
    "MaxRegistries",
    "LastUpdateUtc",
)


@_attrs_define
class TenantEntitlementsInput:
    """
    Attributes:
        tenant_id (str | Unset):
        plan_name (None | str | Unset):
        max_users (int | None | Unset):
        max_captains (int | None | Unset):
        max_harbors (int | None | Unset):
        max_vessels (int | None | Unset):
        max_employees (int | None | Unset):
        max_executives (int | None | Unset):
        max_shadow_replays_per_day (int | None | Unset):
        max_peers (int | None | Unset):
        max_peer_tasks_per_hour (int | None | Unset):
        max_concurrent_missions (int | None | Unset):
        max_standing_orders (int | None | Unset):
        max_wakes_per_day (int | None | Unset):
        max_triggers (int | None | Unset):
        retention_days (int | None | Unset):
        max_artifact_storage_bytes (int | None | Unset):
        max_scratch_storage_bytes (int | None | Unset):
        max_tool_servers (int | None | Unset):
        finding_retention_days (int | None | Unset):
        message_retention_days (int | None | Unset):
        max_secrets (int | None | Unset):
        max_registries (int | None | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    tenant_id: str | Unset = UNSET
    plan_name: None | str | Unset = UNSET
    max_users: int | None | Unset = UNSET
    max_captains: int | None | Unset = UNSET
    max_harbors: int | None | Unset = UNSET
    max_vessels: int | None | Unset = UNSET
    max_employees: int | None | Unset = UNSET
    max_executives: int | None | Unset = UNSET
    max_shadow_replays_per_day: int | None | Unset = UNSET
    max_peers: int | None | Unset = UNSET
    max_peer_tasks_per_hour: int | None | Unset = UNSET
    max_concurrent_missions: int | None | Unset = UNSET
    max_standing_orders: int | None | Unset = UNSET
    max_wakes_per_day: int | None | Unset = UNSET
    max_triggers: int | None | Unset = UNSET
    retention_days: int | None | Unset = UNSET
    max_artifact_storage_bytes: int | None | Unset = UNSET
    max_scratch_storage_bytes: int | None | Unset = UNSET
    max_tool_servers: int | None | Unset = UNSET
    finding_retention_days: int | None | Unset = UNSET
    message_retention_days: int | None | Unset = UNSET
    max_secrets: int | None | Unset = UNSET
    max_registries: int | None | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id = self.tenant_id

        plan_name: None | str | Unset
        if isinstance(self.plan_name, Unset):
            plan_name = UNSET
        else:
            plan_name = self.plan_name

        max_users: int | None | Unset
        if isinstance(self.max_users, Unset):
            max_users = UNSET
        else:
            max_users = self.max_users

        max_captains: int | None | Unset
        if isinstance(self.max_captains, Unset):
            max_captains = UNSET
        else:
            max_captains = self.max_captains

        max_harbors: int | None | Unset
        if isinstance(self.max_harbors, Unset):
            max_harbors = UNSET
        else:
            max_harbors = self.max_harbors

        max_vessels: int | None | Unset
        if isinstance(self.max_vessels, Unset):
            max_vessels = UNSET
        else:
            max_vessels = self.max_vessels

        max_employees: int | None | Unset
        if isinstance(self.max_employees, Unset):
            max_employees = UNSET
        else:
            max_employees = self.max_employees

        max_executives: int | None | Unset
        if isinstance(self.max_executives, Unset):
            max_executives = UNSET
        else:
            max_executives = self.max_executives

        max_shadow_replays_per_day: int | None | Unset
        if isinstance(self.max_shadow_replays_per_day, Unset):
            max_shadow_replays_per_day = UNSET
        else:
            max_shadow_replays_per_day = self.max_shadow_replays_per_day

        max_peers: int | None | Unset
        if isinstance(self.max_peers, Unset):
            max_peers = UNSET
        else:
            max_peers = self.max_peers

        max_peer_tasks_per_hour: int | None | Unset
        if isinstance(self.max_peer_tasks_per_hour, Unset):
            max_peer_tasks_per_hour = UNSET
        else:
            max_peer_tasks_per_hour = self.max_peer_tasks_per_hour

        max_concurrent_missions: int | None | Unset
        if isinstance(self.max_concurrent_missions, Unset):
            max_concurrent_missions = UNSET
        else:
            max_concurrent_missions = self.max_concurrent_missions

        max_standing_orders: int | None | Unset
        if isinstance(self.max_standing_orders, Unset):
            max_standing_orders = UNSET
        else:
            max_standing_orders = self.max_standing_orders

        max_wakes_per_day: int | None | Unset
        if isinstance(self.max_wakes_per_day, Unset):
            max_wakes_per_day = UNSET
        else:
            max_wakes_per_day = self.max_wakes_per_day

        max_triggers: int | None | Unset
        if isinstance(self.max_triggers, Unset):
            max_triggers = UNSET
        else:
            max_triggers = self.max_triggers

        retention_days: int | None | Unset
        if isinstance(self.retention_days, Unset):
            retention_days = UNSET
        else:
            retention_days = self.retention_days

        max_artifact_storage_bytes: int | None | Unset
        if isinstance(self.max_artifact_storage_bytes, Unset):
            max_artifact_storage_bytes = UNSET
        else:
            max_artifact_storage_bytes = self.max_artifact_storage_bytes

        max_scratch_storage_bytes: int | None | Unset
        if isinstance(self.max_scratch_storage_bytes, Unset):
            max_scratch_storage_bytes = UNSET
        else:
            max_scratch_storage_bytes = self.max_scratch_storage_bytes

        max_tool_servers: int | None | Unset
        if isinstance(self.max_tool_servers, Unset):
            max_tool_servers = UNSET
        else:
            max_tool_servers = self.max_tool_servers

        finding_retention_days: int | None | Unset
        if isinstance(self.finding_retention_days, Unset):
            finding_retention_days = UNSET
        else:
            finding_retention_days = self.finding_retention_days

        message_retention_days: int | None | Unset
        if isinstance(self.message_retention_days, Unset):
            message_retention_days = UNSET
        else:
            message_retention_days = self.message_retention_days

        max_secrets: int | None | Unset
        if isinstance(self.max_secrets, Unset):
            max_secrets = UNSET
        else:
            max_secrets = self.max_secrets

        max_registries: int | None | Unset
        if isinstance(self.max_registries, Unset):
            max_registries = UNSET
        else:
            max_registries = self.max_registries

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if plan_name is not UNSET:
            field_dict["PlanName"] = plan_name
        if max_users is not UNSET:
            field_dict["MaxUsers"] = max_users
        if max_captains is not UNSET:
            field_dict["MaxCaptains"] = max_captains
        if max_harbors is not UNSET:
            field_dict["MaxHarbors"] = max_harbors
        if max_vessels is not UNSET:
            field_dict["MaxVessels"] = max_vessels
        if max_employees is not UNSET:
            field_dict["MaxEmployees"] = max_employees
        if max_executives is not UNSET:
            field_dict["MaxExecutives"] = max_executives
        if max_shadow_replays_per_day is not UNSET:
            field_dict["MaxShadowReplaysPerDay"] = max_shadow_replays_per_day
        if max_peers is not UNSET:
            field_dict["MaxPeers"] = max_peers
        if max_peer_tasks_per_hour is not UNSET:
            field_dict["MaxPeerTasksPerHour"] = max_peer_tasks_per_hour
        if max_concurrent_missions is not UNSET:
            field_dict["MaxConcurrentMissions"] = max_concurrent_missions
        if max_standing_orders is not UNSET:
            field_dict["MaxStandingOrders"] = max_standing_orders
        if max_wakes_per_day is not UNSET:
            field_dict["MaxWakesPerDay"] = max_wakes_per_day
        if max_triggers is not UNSET:
            field_dict["MaxTriggers"] = max_triggers
        if retention_days is not UNSET:
            field_dict["RetentionDays"] = retention_days
        if max_artifact_storage_bytes is not UNSET:
            field_dict["MaxArtifactStorageBytes"] = max_artifact_storage_bytes
        if max_scratch_storage_bytes is not UNSET:
            field_dict["MaxScratchStorageBytes"] = max_scratch_storage_bytes
        if max_tool_servers is not UNSET:
            field_dict["MaxToolServers"] = max_tool_servers
        if finding_retention_days is not UNSET:
            field_dict["FindingRetentionDays"] = finding_retention_days
        if message_retention_days is not UNSET:
            field_dict["MessageRetentionDays"] = message_retention_days
        if max_secrets is not UNSET:
            field_dict["MaxSecrets"] = max_secrets
        if max_registries is not UNSET:
            field_dict["MaxRegistries"] = max_registries
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tenant_id = d.pop("TenantId", UNSET)

        def _parse_plan_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        plan_name = _parse_plan_name(d.pop("PlanName", UNSET))

        def _parse_max_users(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_users = _parse_max_users(d.pop("MaxUsers", UNSET))

        def _parse_max_captains(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_captains = _parse_max_captains(d.pop("MaxCaptains", UNSET))

        def _parse_max_harbors(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_harbors = _parse_max_harbors(d.pop("MaxHarbors", UNSET))

        def _parse_max_vessels(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_vessels = _parse_max_vessels(d.pop("MaxVessels", UNSET))

        def _parse_max_employees(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_employees = _parse_max_employees(d.pop("MaxEmployees", UNSET))

        def _parse_max_executives(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_executives = _parse_max_executives(d.pop("MaxExecutives", UNSET))

        def _parse_max_shadow_replays_per_day(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_shadow_replays_per_day = _parse_max_shadow_replays_per_day(d.pop("MaxShadowReplaysPerDay", UNSET))

        def _parse_max_peers(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_peers = _parse_max_peers(d.pop("MaxPeers", UNSET))

        def _parse_max_peer_tasks_per_hour(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_peer_tasks_per_hour = _parse_max_peer_tasks_per_hour(d.pop("MaxPeerTasksPerHour", UNSET))

        def _parse_max_concurrent_missions(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_concurrent_missions = _parse_max_concurrent_missions(d.pop("MaxConcurrentMissions", UNSET))

        def _parse_max_standing_orders(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_standing_orders = _parse_max_standing_orders(d.pop("MaxStandingOrders", UNSET))

        def _parse_max_wakes_per_day(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_wakes_per_day = _parse_max_wakes_per_day(d.pop("MaxWakesPerDay", UNSET))

        def _parse_max_triggers(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_triggers = _parse_max_triggers(d.pop("MaxTriggers", UNSET))

        def _parse_retention_days(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        retention_days = _parse_retention_days(d.pop("RetentionDays", UNSET))

        def _parse_max_artifact_storage_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_artifact_storage_bytes = _parse_max_artifact_storage_bytes(d.pop("MaxArtifactStorageBytes", UNSET))

        def _parse_max_scratch_storage_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_scratch_storage_bytes = _parse_max_scratch_storage_bytes(d.pop("MaxScratchStorageBytes", UNSET))

        def _parse_max_tool_servers(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_tool_servers = _parse_max_tool_servers(d.pop("MaxToolServers", UNSET))

        def _parse_finding_retention_days(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        finding_retention_days = _parse_finding_retention_days(d.pop("FindingRetentionDays", UNSET))

        def _parse_message_retention_days(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        message_retention_days = _parse_message_retention_days(d.pop("MessageRetentionDays", UNSET))

        def _parse_max_secrets(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_secrets = _parse_max_secrets(d.pop("MaxSecrets", UNSET))

        def _parse_max_registries(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_registries = _parse_max_registries(d.pop("MaxRegistries", UNSET))

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        tenant_entitlements_input = cls(
            tenant_id=tenant_id,
            plan_name=plan_name,
            max_users=max_users,
            max_captains=max_captains,
            max_harbors=max_harbors,
            max_vessels=max_vessels,
            max_employees=max_employees,
            max_executives=max_executives,
            max_shadow_replays_per_day=max_shadow_replays_per_day,
            max_peers=max_peers,
            max_peer_tasks_per_hour=max_peer_tasks_per_hour,
            max_concurrent_missions=max_concurrent_missions,
            max_standing_orders=max_standing_orders,
            max_wakes_per_day=max_wakes_per_day,
            max_triggers=max_triggers,
            retention_days=retention_days,
            max_artifact_storage_bytes=max_artifact_storage_bytes,
            max_scratch_storage_bytes=max_scratch_storage_bytes,
            max_tool_servers=max_tool_servers,
            finding_retention_days=finding_retention_days,
            message_retention_days=message_retention_days,
            max_secrets=max_secrets,
            max_registries=max_registries,
            last_update_utc=last_update_utc,
        )

        tenant_entitlements_input.additional_properties = d
        return tenant_entitlements_input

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
