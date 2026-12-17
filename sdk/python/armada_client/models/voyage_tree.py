from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.mission_tree_node import MissionTreeNode


T = TypeVar("T", bound="VoyageTree")

_WIRE_NAMES = camel_names(
    "VoyageId",
    "Title",
    "TotalMissions",
    "Truncated",
    "MaxDepth",
    "Roots",
)


@_attrs_define
class VoyageTree:
    """
    Attributes:
        voyage_id (str):
        title (str):
        total_missions (int):
        truncated (bool):
        max_depth (int):
        roots (list[MissionTreeNode]):
    """

    voyage_id: str
    title: str
    total_missions: int
    truncated: bool
    max_depth: int
    roots: list[MissionTreeNode]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        voyage_id = self.voyage_id

        title = self.title

        total_missions = self.total_missions

        truncated = self.truncated

        max_depth = self.max_depth

        roots = []
        for roots_item_data in self.roots:
            roots_item = roots_item_data.to_dict()
            roots.append(roots_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VoyageId": voyage_id,
                "Title": title,
                "TotalMissions": total_missions,
                "Truncated": truncated,
                "MaxDepth": max_depth,
                "Roots": roots,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_tree_node import MissionTreeNode  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        voyage_id = d.pop("VoyageId")

        title = d.pop("Title")

        total_missions = d.pop("TotalMissions")

        truncated = d.pop("Truncated")

        max_depth = d.pop("MaxDepth")

        roots = []
        _roots = d.pop("Roots")
        for roots_item_data in _roots:
            roots_item = MissionTreeNode.from_dict(roots_item_data)

            roots.append(roots_item)

        voyage_tree = cls(
            voyage_id=voyage_id,
            title=title,
            total_missions=total_missions,
            truncated=truncated,
            max_depth=max_depth,
            roots=roots,
        )

        voyage_tree.additional_properties = d
        return voyage_tree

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
