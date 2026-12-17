from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.voyage import Voyage
    from ..models.voyage_blocker_report import VoyageBlockerReport
    from ..models.voyage_progress_mission_counts_by_status import VoyageProgressMissionCountsByStatus


T = TypeVar("T", bound="VoyageProgress")

_WIRE_NAMES = camel_names(
    "Voyage",
    "TotalMissions",
    "CompletedMissions",
    "FailedMissions",
    "InProgressMissions",
    "MissionCountsByStatus",
    "VesselCount",
    "VesselId",
    "Blockers",
)


@_attrs_define
class VoyageProgress:
    """
    Attributes:
        voyage (Voyage):
        total_missions (int):
        completed_missions (int):
        failed_missions (int):
        in_progress_missions (int):
        mission_counts_by_status (VoyageProgressMissionCountsByStatus):
        vessel_count (int):
        vessel_id (None | str | Unset):
        blockers (None | Unset | VoyageBlockerReport):
    """

    voyage: Voyage
    total_missions: int
    completed_missions: int
    failed_missions: int
    in_progress_missions: int
    mission_counts_by_status: VoyageProgressMissionCountsByStatus
    vessel_count: int
    vessel_id: None | str | Unset = UNSET
    blockers: None | Unset | VoyageBlockerReport = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.voyage_blocker_report import VoyageBlockerReport  # noqa: PLC0415

        voyage = self.voyage.to_dict()

        total_missions = self.total_missions

        completed_missions = self.completed_missions

        failed_missions = self.failed_missions

        in_progress_missions = self.in_progress_missions

        mission_counts_by_status = self.mission_counts_by_status.to_dict()

        vessel_count = self.vessel_count

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        blockers: dict[str, Any] | None | Unset
        if isinstance(self.blockers, Unset):
            blockers = UNSET
        elif isinstance(self.blockers, VoyageBlockerReport):
            blockers = self.blockers.to_dict()
        else:
            blockers = self.blockers

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Voyage": voyage,
                "TotalMissions": total_missions,
                "CompletedMissions": completed_missions,
                "FailedMissions": failed_missions,
                "InProgressMissions": in_progress_missions,
                "MissionCountsByStatus": mission_counts_by_status,
                "VesselCount": vessel_count,
            }
        )
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if blockers is not UNSET:
            field_dict["Blockers"] = blockers

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.voyage import Voyage  # noqa: PLC0415
        from ..models.voyage_blocker_report import VoyageBlockerReport  # noqa: PLC0415
        from ..models.voyage_progress_mission_counts_by_status import VoyageProgressMissionCountsByStatus  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        voyage = Voyage.from_dict(d.pop("Voyage"))

        total_missions = d.pop("TotalMissions")

        completed_missions = d.pop("CompletedMissions")

        failed_missions = d.pop("FailedMissions")

        in_progress_missions = d.pop("InProgressMissions")

        mission_counts_by_status = VoyageProgressMissionCountsByStatus.from_dict(d.pop("MissionCountsByStatus"))

        vessel_count = d.pop("VesselCount")

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_blockers(data: object) -> None | Unset | VoyageBlockerReport:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                blockers_type_0 = VoyageBlockerReport.from_dict(data)

                return blockers_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VoyageBlockerReport, data)

        blockers = _parse_blockers(d.pop("Blockers", UNSET))

        voyage_progress = cls(
            voyage=voyage,
            total_missions=total_missions,
            completed_missions=completed_missions,
            failed_missions=failed_missions,
            in_progress_missions=in_progress_missions,
            mission_counts_by_status=mission_counts_by_status,
            vessel_count=vessel_count,
            vessel_id=vessel_id,
            blockers=blockers,
        )

        voyage_progress.additional_properties = d
        return voyage_progress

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
