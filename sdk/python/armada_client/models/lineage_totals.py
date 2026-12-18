from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="LineageTotals")

_WIRE_NAMES = camel_names(
    "Lineages",
    "Turns",
    "Missions",
    "HighestHop",
    "GreatestDepth",
    "Work",
)


@_attrs_define
class LineageTotals:
    """
    Attributes:
        lineages (int):
        turns (int):
        missions (int):
        highest_hop (int):
        greatest_depth (int):
        work (int):
    """

    lineages: int
    turns: int
    missions: int
    highest_hop: int
    greatest_depth: int
    work: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        lineages = self.lineages

        turns = self.turns

        missions = self.missions

        highest_hop = self.highest_hop

        greatest_depth = self.greatest_depth

        work = self.work

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Lineages": lineages,
                "Turns": turns,
                "Missions": missions,
                "HighestHop": highest_hop,
                "GreatestDepth": greatest_depth,
                "Work": work,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        lineages = d.pop("Lineages")

        turns = d.pop("Turns")

        missions = d.pop("Missions")

        highest_hop = d.pop("HighestHop")

        greatest_depth = d.pop("GreatestDepth")

        work = d.pop("Work")

        lineage_totals = cls(
            lineages=lineages,
            turns=turns,
            missions=missions,
            highest_hop=highest_hop,
            greatest_depth=greatest_depth,
            work=work,
        )

        lineage_totals.additional_properties = d
        return lineage_totals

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
