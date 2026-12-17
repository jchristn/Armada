from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.mission_summary import MissionSummary


T = TypeVar("T", bound="MissionTreeNode")

_WIRE_NAMES = camel_names(
    "Mission",
    "Stages",
    "Children",
)


@_attrs_define
class MissionTreeNode:
    """
    Attributes:
        mission (MissionSummary):
        stages (list[MissionSummary]):
        children (list[MissionTreeNode]):
    """

    mission: MissionSummary
    stages: list[MissionSummary]
    children: list[MissionTreeNode]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission = self.mission.to_dict()

        stages = []
        for stages_item_data in self.stages:
            stages_item = stages_item_data.to_dict()
            stages.append(stages_item)

        children = []
        for children_item_data in self.children:
            children_item = children_item_data.to_dict()
            children.append(children_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Mission": mission,
                "Stages": stages,
                "Children": children,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_summary import MissionSummary  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission = MissionSummary.from_dict(d.pop("Mission"))

        stages = []
        _stages = d.pop("Stages")
        for stages_item_data in _stages:
            stages_item = MissionSummary.from_dict(stages_item_data)

            stages.append(stages_item)

        children = []
        _children = d.pop("Children")
        for children_item_data in _children:
            children_item = MissionTreeNode.from_dict(children_item_data)

            children.append(children_item)

        mission_tree_node = cls(
            mission=mission,
            stages=stages,
            children=children,
        )

        mission_tree_node.additional_properties = d
        return mission_tree_node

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
