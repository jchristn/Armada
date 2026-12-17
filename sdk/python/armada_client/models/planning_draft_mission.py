from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="PlanningDraftMission")

_WIRE_NAMES = camel_names(
    "Title",
    "Description",
    "OwnedPaths",
    "Key",
    "ParentKey",
)


@_attrs_define
class PlanningDraftMission:
    """
    Attributes:
        title (str):
        description (str):
        owned_paths (list[str]):
        key (None | str | Unset):
        parent_key (None | str | Unset):
    """

    title: str
    description: str
    owned_paths: list[str]
    key: None | str | Unset = UNSET
    parent_key: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        title = self.title

        description = self.description

        owned_paths = self.owned_paths

        key: None | str | Unset
        if isinstance(self.key, Unset):
            key = UNSET
        else:
            key = self.key

        parent_key: None | str | Unset
        if isinstance(self.parent_key, Unset):
            parent_key = UNSET
        else:
            parent_key = self.parent_key

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Title": title,
                "Description": description,
                "OwnedPaths": owned_paths,
            }
        )
        if key is not UNSET:
            field_dict["Key"] = key
        if parent_key is not UNSET:
            field_dict["ParentKey"] = parent_key

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        title = d.pop("Title")

        description = d.pop("Description")

        owned_paths = cast(list[str], d.pop("OwnedPaths"))

        def _parse_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key = _parse_key(d.pop("Key", UNSET))

        def _parse_parent_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_key = _parse_parent_key(d.pop("ParentKey", UNSET))

        planning_draft_mission = cls(
            title=title,
            description=description,
            owned_paths=owned_paths,
            key=key,
            parent_key=parent_key,
        )

        planning_draft_mission.additional_properties = d
        return planning_draft_mission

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
