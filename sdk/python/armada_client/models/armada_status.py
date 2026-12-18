from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.armada_event import ArmadaEvent
    from ..models.armada_status_missions_by_status import ArmadaStatusMissionsByStatus
    from ..models.remote_tunnel_status import RemoteTunnelStatus


T = TypeVar("T", bound="ArmadaStatus")

_WIRE_NAMES = camel_names(
    "TotalCaptains",
    "HostedMode",
    "IdleCaptains",
    "WorkingCaptains",
    "StalledCaptains",
    "ActiveVoyages",
    "InProgressVoyages",
    "OpenVoyages",
    "MemoryPressureDeferrals",
    "MissionsByStatus",
    "RecentEvents",
    "TimestampUtc",
    "RemoteTunnel",
)


@_attrs_define
class ArmadaStatus:
    """
    Attributes:
        total_captains (int):
        hosted_mode (bool):
        idle_captains (int):
        working_captains (int):
        stalled_captains (int):
        active_voyages (int):
        in_progress_voyages (int):
        open_voyages (int):
        memory_pressure_deferrals (int):
        missions_by_status (ArmadaStatusMissionsByStatus):
        recent_events (list[ArmadaEvent]):
        timestamp_utc (datetime.datetime):
        remote_tunnel (RemoteTunnelStatus):
    """

    total_captains: int
    hosted_mode: bool
    idle_captains: int
    working_captains: int
    stalled_captains: int
    active_voyages: int
    in_progress_voyages: int
    open_voyages: int
    memory_pressure_deferrals: int
    missions_by_status: ArmadaStatusMissionsByStatus
    recent_events: list[ArmadaEvent]
    timestamp_utc: datetime.datetime
    remote_tunnel: RemoteTunnelStatus
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        total_captains = self.total_captains

        hosted_mode = self.hosted_mode

        idle_captains = self.idle_captains

        working_captains = self.working_captains

        stalled_captains = self.stalled_captains

        active_voyages = self.active_voyages

        in_progress_voyages = self.in_progress_voyages

        open_voyages = self.open_voyages

        memory_pressure_deferrals = self.memory_pressure_deferrals

        missions_by_status = self.missions_by_status.to_dict()

        recent_events = []
        for recent_events_item_data in self.recent_events:
            recent_events_item = recent_events_item_data.to_dict()
            recent_events.append(recent_events_item)

        timestamp_utc = utc_text(self.timestamp_utc)

        remote_tunnel = self.remote_tunnel.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TotalCaptains": total_captains,
                "HostedMode": hosted_mode,
                "IdleCaptains": idle_captains,
                "WorkingCaptains": working_captains,
                "StalledCaptains": stalled_captains,
                "ActiveVoyages": active_voyages,
                "InProgressVoyages": in_progress_voyages,
                "OpenVoyages": open_voyages,
                "MemoryPressureDeferrals": memory_pressure_deferrals,
                "MissionsByStatus": missions_by_status,
                "RecentEvents": recent_events,
                "TimestampUtc": timestamp_utc,
                "RemoteTunnel": remote_tunnel,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.armada_event import ArmadaEvent  # noqa: PLC0415
        from ..models.armada_status_missions_by_status import ArmadaStatusMissionsByStatus  # noqa: PLC0415
        from ..models.remote_tunnel_status import RemoteTunnelStatus  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        total_captains = d.pop("TotalCaptains")

        hosted_mode = d.pop("HostedMode")

        idle_captains = d.pop("IdleCaptains")

        working_captains = d.pop("WorkingCaptains")

        stalled_captains = d.pop("StalledCaptains")

        active_voyages = d.pop("ActiveVoyages")

        in_progress_voyages = d.pop("InProgressVoyages")

        open_voyages = d.pop("OpenVoyages")

        memory_pressure_deferrals = d.pop("MemoryPressureDeferrals")

        missions_by_status = ArmadaStatusMissionsByStatus.from_dict(d.pop("MissionsByStatus"))

        recent_events = []
        _recent_events = d.pop("RecentEvents")
        for recent_events_item_data in _recent_events:
            recent_events_item = ArmadaEvent.from_dict(recent_events_item_data)

            recent_events.append(recent_events_item)

        timestamp_utc = datetime.datetime.fromisoformat(d.pop("TimestampUtc"))

        remote_tunnel = RemoteTunnelStatus.from_dict(d.pop("RemoteTunnel"))

        armada_status = cls(
            total_captains=total_captains,
            hosted_mode=hosted_mode,
            idle_captains=idle_captains,
            working_captains=working_captains,
            stalled_captains=stalled_captains,
            active_voyages=active_voyages,
            in_progress_voyages=in_progress_voyages,
            open_voyages=open_voyages,
            memory_pressure_deferrals=memory_pressure_deferrals,
            missions_by_status=missions_by_status,
            recent_events=recent_events,
            timestamp_utc=timestamp_utc,
            remote_tunnel=remote_tunnel,
        )

        armada_status.additional_properties = d
        return armada_status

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
