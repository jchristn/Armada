from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.slot_wait_statistics import SlotWaitStatistics
    from ..models.vessel_voyage_slot_usage import VesselVoyageSlotUsage
    from ..models.waiting_mission_info import WaitingMissionInfo


T = TypeVar("T", bound="VesselConcurrency")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Name",
    "MaxParallelVoyages",
    "MaxParallelMissionsPerVoyage",
    "VoyageSlotsInUse",
    "RunningMissions",
    "HoldingVoyages",
    "Waiting",
    "WaitingCount",
    "SlotWait24h",
    "SlotWait7d",
    "ComputedUtc",
)


@_attrs_define
class VesselConcurrency:
    """
    Attributes:
        vessel_id (str):
        name (str):
        max_parallel_voyages (int):
        max_parallel_missions_per_voyage (int):
        voyage_slots_in_use (int):
        running_missions (int):
        holding_voyages (list[VesselVoyageSlotUsage]):
        waiting (list[WaitingMissionInfo]):
        waiting_count (int):
        slot_wait_24_h (SlotWaitStatistics):
        slot_wait_7_d (SlotWaitStatistics):
        computed_utc (datetime.datetime):
    """

    vessel_id: str
    name: str
    max_parallel_voyages: int
    max_parallel_missions_per_voyage: int
    voyage_slots_in_use: int
    running_missions: int
    holding_voyages: list[VesselVoyageSlotUsage]
    waiting: list[WaitingMissionInfo]
    waiting_count: int
    slot_wait_24_h: SlotWaitStatistics
    slot_wait_7_d: SlotWaitStatistics
    computed_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        name = self.name

        max_parallel_voyages = self.max_parallel_voyages

        max_parallel_missions_per_voyage = self.max_parallel_missions_per_voyage

        voyage_slots_in_use = self.voyage_slots_in_use

        running_missions = self.running_missions

        holding_voyages = []
        for holding_voyages_item_data in self.holding_voyages:
            holding_voyages_item = holding_voyages_item_data.to_dict()
            holding_voyages.append(holding_voyages_item)

        waiting = []
        for waiting_item_data in self.waiting:
            waiting_item = waiting_item_data.to_dict()
            waiting.append(waiting_item)

        waiting_count = self.waiting_count

        slot_wait_24_h = self.slot_wait_24_h.to_dict()

        slot_wait_7_d = self.slot_wait_7_d.to_dict()

        computed_utc = utc_text(self.computed_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "Name": name,
                "MaxParallelVoyages": max_parallel_voyages,
                "MaxParallelMissionsPerVoyage": max_parallel_missions_per_voyage,
                "VoyageSlotsInUse": voyage_slots_in_use,
                "RunningMissions": running_missions,
                "HoldingVoyages": holding_voyages,
                "Waiting": waiting,
                "WaitingCount": waiting_count,
                "SlotWait24h": slot_wait_24_h,
                "SlotWait7d": slot_wait_7_d,
                "ComputedUtc": computed_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.slot_wait_statistics import SlotWaitStatistics  # noqa: PLC0415
        from ..models.vessel_voyage_slot_usage import VesselVoyageSlotUsage  # noqa: PLC0415
        from ..models.waiting_mission_info import WaitingMissionInfo  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        name = d.pop("Name")

        max_parallel_voyages = d.pop("MaxParallelVoyages")

        max_parallel_missions_per_voyage = d.pop("MaxParallelMissionsPerVoyage")

        voyage_slots_in_use = d.pop("VoyageSlotsInUse")

        running_missions = d.pop("RunningMissions")

        holding_voyages = []
        _holding_voyages = d.pop("HoldingVoyages")
        for holding_voyages_item_data in _holding_voyages:
            holding_voyages_item = VesselVoyageSlotUsage.from_dict(holding_voyages_item_data)

            holding_voyages.append(holding_voyages_item)

        waiting = []
        _waiting = d.pop("Waiting")
        for waiting_item_data in _waiting:
            waiting_item = WaitingMissionInfo.from_dict(waiting_item_data)

            waiting.append(waiting_item)

        waiting_count = d.pop("WaitingCount")

        slot_wait_24_h = SlotWaitStatistics.from_dict(d.pop("SlotWait24h"))

        slot_wait_7_d = SlotWaitStatistics.from_dict(d.pop("SlotWait7d"))

        computed_utc = datetime.datetime.fromisoformat(d.pop("ComputedUtc"))

        vessel_concurrency = cls(
            vessel_id=vessel_id,
            name=name,
            max_parallel_voyages=max_parallel_voyages,
            max_parallel_missions_per_voyage=max_parallel_missions_per_voyage,
            voyage_slots_in_use=voyage_slots_in_use,
            running_missions=running_missions,
            holding_voyages=holding_voyages,
            waiting=waiting,
            waiting_count=waiting_count,
            slot_wait_24_h=slot_wait_24_h,
            slot_wait_7_d=slot_wait_7_d,
            computed_utc=computed_utc,
        )

        vessel_concurrency.additional_properties = d
        return vessel_concurrency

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
