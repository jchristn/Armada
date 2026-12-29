from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ConversationFolderUpdateRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Collapsed",
    "ParentFolderId",
    "BeforeFolderId",
)


@_attrs_define
class ConversationFolderUpdateRequest:
    """
    Attributes:
        name (None | str | Unset):
        collapsed (bool | None | Unset):
        parent_folder_id (None | str | Unset):
        before_folder_id (None | str | Unset):
    """

    name: None | str | Unset = UNSET
    collapsed: bool | None | Unset = UNSET
    parent_folder_id: None | str | Unset = UNSET
    before_folder_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        collapsed: bool | None | Unset
        if isinstance(self.collapsed, Unset):
            collapsed = UNSET
        else:
            collapsed = self.collapsed

        parent_folder_id: None | str | Unset
        if isinstance(self.parent_folder_id, Unset):
            parent_folder_id = UNSET
        else:
            parent_folder_id = self.parent_folder_id

        before_folder_id: None | str | Unset
        if isinstance(self.before_folder_id, Unset):
            before_folder_id = UNSET
        else:
            before_folder_id = self.before_folder_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if collapsed is not UNSET:
            field_dict["Collapsed"] = collapsed
        if parent_folder_id is not UNSET:
            field_dict["ParentFolderId"] = parent_folder_id
        if before_folder_id is not UNSET:
            field_dict["BeforeFolderId"] = before_folder_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_collapsed(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        collapsed = _parse_collapsed(d.pop("Collapsed", UNSET))

        def _parse_parent_folder_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_folder_id = _parse_parent_folder_id(d.pop("ParentFolderId", UNSET))

        def _parse_before_folder_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        before_folder_id = _parse_before_folder_id(d.pop("BeforeFolderId", UNSET))

        conversation_folder_update_request = cls(
            name=name,
            collapsed=collapsed,
            parent_folder_id=parent_folder_id,
            before_folder_id=before_folder_id,
        )

        conversation_folder_update_request.additional_properties = d
        return conversation_folder_update_request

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
