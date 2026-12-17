from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_cascade_edge import BlackBoxCascadeEdge
    from ..models.black_box_cascade_node import BlackBoxCascadeNode


T = TypeVar("T", bound="BlackBoxCascadeGraph")

_WIRE_NAMES = camel_names(
    "VoyageId",
    "VoyageStatus",
    "Nodes",
    "Edges",
    "MissionCount",
    "Truncated",
    "VoyageTitle",
    "EntryId",
    "RootMissionId",
    "RootEntryId",
)


@_attrs_define
class BlackBoxCascadeGraph:
    """
    Attributes:
        voyage_id (str):
        voyage_status (str):
        nodes (list[BlackBoxCascadeNode]):
        edges (list[BlackBoxCascadeEdge]):
        mission_count (int):
        truncated (bool):
        voyage_title (None | str | Unset):
        entry_id (None | str | Unset):
        root_mission_id (None | str | Unset):
        root_entry_id (None | str | Unset):
    """

    voyage_id: str
    voyage_status: str
    nodes: list[BlackBoxCascadeNode]
    edges: list[BlackBoxCascadeEdge]
    mission_count: int
    truncated: bool
    voyage_title: None | str | Unset = UNSET
    entry_id: None | str | Unset = UNSET
    root_mission_id: None | str | Unset = UNSET
    root_entry_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        voyage_id = self.voyage_id

        voyage_status = self.voyage_status

        nodes = []
        for nodes_item_data in self.nodes:
            nodes_item = nodes_item_data.to_dict()
            nodes.append(nodes_item)

        edges = []
        for edges_item_data in self.edges:
            edges_item = edges_item_data.to_dict()
            edges.append(edges_item)

        mission_count = self.mission_count

        truncated = self.truncated

        voyage_title: None | str | Unset
        if isinstance(self.voyage_title, Unset):
            voyage_title = UNSET
        else:
            voyage_title = self.voyage_title

        entry_id: None | str | Unset
        if isinstance(self.entry_id, Unset):
            entry_id = UNSET
        else:
            entry_id = self.entry_id

        root_mission_id: None | str | Unset
        if isinstance(self.root_mission_id, Unset):
            root_mission_id = UNSET
        else:
            root_mission_id = self.root_mission_id

        root_entry_id: None | str | Unset
        if isinstance(self.root_entry_id, Unset):
            root_entry_id = UNSET
        else:
            root_entry_id = self.root_entry_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VoyageId": voyage_id,
                "VoyageStatus": voyage_status,
                "Nodes": nodes,
                "Edges": edges,
                "MissionCount": mission_count,
                "Truncated": truncated,
            }
        )
        if voyage_title is not UNSET:
            field_dict["VoyageTitle"] = voyage_title
        if entry_id is not UNSET:
            field_dict["EntryId"] = entry_id
        if root_mission_id is not UNSET:
            field_dict["RootMissionId"] = root_mission_id
        if root_entry_id is not UNSET:
            field_dict["RootEntryId"] = root_entry_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_cascade_edge import BlackBoxCascadeEdge  # noqa: PLC0415
        from ..models.black_box_cascade_node import BlackBoxCascadeNode  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        voyage_id = d.pop("VoyageId")

        voyage_status = d.pop("VoyageStatus")

        nodes = []
        _nodes = d.pop("Nodes")
        for nodes_item_data in _nodes:
            nodes_item = BlackBoxCascadeNode.from_dict(nodes_item_data)

            nodes.append(nodes_item)

        edges = []
        _edges = d.pop("Edges")
        for edges_item_data in _edges:
            edges_item = BlackBoxCascadeEdge.from_dict(edges_item_data)

            edges.append(edges_item)

        mission_count = d.pop("MissionCount")

        truncated = d.pop("Truncated")

        def _parse_voyage_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_title = _parse_voyage_title(d.pop("VoyageTitle", UNSET))

        def _parse_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entry_id = _parse_entry_id(d.pop("EntryId", UNSET))

        def _parse_root_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_mission_id = _parse_root_mission_id(d.pop("RootMissionId", UNSET))

        def _parse_root_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_entry_id = _parse_root_entry_id(d.pop("RootEntryId", UNSET))

        black_box_cascade_graph = cls(
            voyage_id=voyage_id,
            voyage_status=voyage_status,
            nodes=nodes,
            edges=edges,
            mission_count=mission_count,
            truncated=truncated,
            voyage_title=voyage_title,
            entry_id=entry_id,
            root_mission_id=root_mission_id,
            root_entry_id=root_entry_id,
        )

        black_box_cascade_graph.additional_properties = d
        return black_box_cascade_graph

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
