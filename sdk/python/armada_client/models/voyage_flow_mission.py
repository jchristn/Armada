from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_branch_strategy_enum import MissionBranchStrategyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.mission_flow_stage import MissionFlowStage


T = TypeVar("T", bound="VoyageFlowMission")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Title",
    "BranchStrategy",
    "WaitForVoyageWorkers",
    "Stages",
    "VesselId",
    "ParentMissionId",
)


@_attrs_define
class VoyageFlowMission:
    """
    Attributes:
        mission_id (str):
        title (str):
        branch_strategy (MissionBranchStrategyEnum):
        wait_for_voyage_workers (bool):
        stages (list[MissionFlowStage]):
        vessel_id (None | str | Unset):
        parent_mission_id (None | str | Unset):
    """

    mission_id: str
    title: str
    branch_strategy: MissionBranchStrategyEnum
    wait_for_voyage_workers: bool
    stages: list[MissionFlowStage]
    vessel_id: None | str | Unset = UNSET
    parent_mission_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_id = self.mission_id

        title = self.title

        branch_strategy = self.branch_strategy.value

        wait_for_voyage_workers = self.wait_for_voyage_workers

        stages = []
        for stages_item_data in self.stages:
            stages_item = stages_item_data.to_dict()
            stages.append(stages_item)

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        parent_mission_id: None | str | Unset
        if isinstance(self.parent_mission_id, Unset):
            parent_mission_id = UNSET
        else:
            parent_mission_id = self.parent_mission_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Title": title,
                "BranchStrategy": branch_strategy,
                "WaitForVoyageWorkers": wait_for_voyage_workers,
                "Stages": stages,
            }
        )
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if parent_mission_id is not UNSET:
            field_dict["ParentMissionId"] = parent_mission_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_flow_stage import MissionFlowStage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        title = d.pop("Title")

        branch_strategy = MissionBranchStrategyEnum(d.pop("BranchStrategy"))

        wait_for_voyage_workers = d.pop("WaitForVoyageWorkers")

        stages = []
        _stages = d.pop("Stages")
        for stages_item_data in _stages:
            stages_item = MissionFlowStage.from_dict(stages_item_data)

            stages.append(stages_item)

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_parent_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_mission_id = _parse_parent_mission_id(d.pop("ParentMissionId", UNSET))

        voyage_flow_mission = cls(
            mission_id=mission_id,
            title=title,
            branch_strategy=branch_strategy,
            wait_for_voyage_workers=wait_for_voyage_workers,
            stages=stages,
            vessel_id=vessel_id,
            parent_mission_id=parent_mission_id,
        )

        voyage_flow_mission.additional_properties = d
        return voyage_flow_mission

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
