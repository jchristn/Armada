from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxCascadeNode")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Status",
    "IsRoot",
    "Title",
    "FailureKind",
    "EntryId",
    "DependsOnMissionId",
)


@_attrs_define
class BlackBoxCascadeNode:
    """
    Attributes:
        mission_id (str):
        status (str):
        is_root (bool):
        title (None | str | Unset):
        failure_kind (None | str | Unset):
        entry_id (None | str | Unset):
        depends_on_mission_id (None | str | Unset):
    """

    mission_id: str
    status: str
    is_root: bool
    title: None | str | Unset = UNSET
    failure_kind: None | str | Unset = UNSET
    entry_id: None | str | Unset = UNSET
    depends_on_mission_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_id = self.mission_id

        status = self.status

        is_root = self.is_root

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        else:
            failure_kind = self.failure_kind

        entry_id: None | str | Unset
        if isinstance(self.entry_id, Unset):
            entry_id = UNSET
        else:
            entry_id = self.entry_id

        depends_on_mission_id: None | str | Unset
        if isinstance(self.depends_on_mission_id, Unset):
            depends_on_mission_id = UNSET
        else:
            depends_on_mission_id = self.depends_on_mission_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Status": status,
                "IsRoot": is_root,
            }
        )
        if title is not UNSET:
            field_dict["Title"] = title
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if entry_id is not UNSET:
            field_dict["EntryId"] = entry_id
        if depends_on_mission_id is not UNSET:
            field_dict["DependsOnMissionId"] = depends_on_mission_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        status = d.pop("Status")

        is_root = d.pop("IsRoot")

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_failure_kind(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_kind = _parse_failure_kind(d.pop("FailureKind", UNSET))

        def _parse_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entry_id = _parse_entry_id(d.pop("EntryId", UNSET))

        def _parse_depends_on_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        depends_on_mission_id = _parse_depends_on_mission_id(d.pop("DependsOnMissionId", UNSET))

        black_box_cascade_node = cls(
            mission_id=mission_id,
            status=status,
            is_root=is_root,
            title=title,
            failure_kind=failure_kind,
            entry_id=entry_id,
            depends_on_mission_id=depends_on_mission_id,
        )

        black_box_cascade_node.additional_properties = d
        return black_box_cascade_node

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
