from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_cascade_edge_kind_enum import BlackBoxCascadeEdgeKindEnum
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxCascadeEdge")

_WIRE_NAMES = camel_names(
    "FromMissionId",
    "ToMissionId",
    "Kind",
)


@_attrs_define
class BlackBoxCascadeEdge:
    """
    Attributes:
        from_mission_id (str):
        to_mission_id (str):
        kind (BlackBoxCascadeEdgeKindEnum):
    """

    from_mission_id: str
    to_mission_id: str
    kind: BlackBoxCascadeEdgeKindEnum
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from_mission_id = self.from_mission_id

        to_mission_id = self.to_mission_id

        kind = self.kind.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "FromMissionId": from_mission_id,
                "ToMissionId": to_mission_id,
                "Kind": kind,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        from_mission_id = d.pop("FromMissionId")

        to_mission_id = d.pop("ToMissionId")

        kind = BlackBoxCascadeEdgeKindEnum(d.pop("Kind"))

        black_box_cascade_edge = cls(
            from_mission_id=from_mission_id,
            to_mission_id=to_mission_id,
            kind=kind,
        )

        black_box_cascade_edge.additional_properties = d
        return black_box_cascade_edge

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
