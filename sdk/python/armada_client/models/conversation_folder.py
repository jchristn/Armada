from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ConversationFolder")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Position",
    "Collapsed",
    "Depth",
    "ConversationCount",
    "TotalFolders",
    "TotalConversations",
    "TotalUnread",
    "TotalArchived",
    "TotalPinned",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "EmployeeId",
    "ParentFolderId",
)


@_attrs_define
class ConversationFolder:
    """
    Attributes:
        id (str):
        name (str):
        position (int):
        collapsed (bool):
        depth (int):
        conversation_count (int):
        total_folders (int):
        total_conversations (int):
        total_unread (int):
        total_archived (int):
        total_pinned (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        employee_id (None | str | Unset):
        parent_folder_id (None | str | Unset):
    """

    id: str
    name: str
    position: int
    collapsed: bool
    depth: int
    conversation_count: int
    total_folders: int
    total_conversations: int
    total_unread: int
    total_archived: int
    total_pinned: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    parent_folder_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        position = self.position

        collapsed = self.collapsed

        depth = self.depth

        conversation_count = self.conversation_count

        total_folders = self.total_folders

        total_conversations = self.total_conversations

        total_unread = self.total_unread

        total_archived = self.total_archived

        total_pinned = self.total_pinned

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        parent_folder_id: None | str | Unset
        if isinstance(self.parent_folder_id, Unset):
            parent_folder_id = UNSET
        else:
            parent_folder_id = self.parent_folder_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Position": position,
                "Collapsed": collapsed,
                "Depth": depth,
                "ConversationCount": conversation_count,
                "TotalFolders": total_folders,
                "TotalConversations": total_conversations,
                "TotalUnread": total_unread,
                "TotalArchived": total_archived,
                "TotalPinned": total_pinned,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if parent_folder_id is not UNSET:
            field_dict["ParentFolderId"] = parent_folder_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        position = d.pop("Position")

        collapsed = d.pop("Collapsed")

        depth = d.pop("Depth")

        conversation_count = d.pop("ConversationCount")

        total_folders = d.pop("TotalFolders")

        total_conversations = d.pop("TotalConversations")

        total_unread = d.pop("TotalUnread")

        total_archived = d.pop("TotalArchived")

        total_pinned = d.pop("TotalPinned")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_parent_folder_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_folder_id = _parse_parent_folder_id(d.pop("ParentFolderId", UNSET))

        conversation_folder = cls(
            id=id,
            name=name,
            position=position,
            collapsed=collapsed,
            depth=depth,
            conversation_count=conversation_count,
            total_folders=total_folders,
            total_conversations=total_conversations,
            total_unread=total_unread,
            total_archived=total_archived,
            total_pinned=total_pinned,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            employee_id=employee_id,
            parent_folder_id=parent_folder_id,
        )

        conversation_folder.additional_properties = d
        return conversation_folder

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
