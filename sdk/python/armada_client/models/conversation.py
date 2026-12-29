from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.cli_permission_policy_enum import CliPermissionPolicyEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.cli_permission_resolution import CliPermissionResolution
    from ..models.selected_playbook import SelectedPlaybook


T = TypeVar("T", bound="Conversation")

_WIRE_NAMES = camel_names(
    "Id",
    "FolderPosition",
    "SelectedPlaybooks",
    "Shared",
    "Title",
    "Pinned",
    "Archived",
    "MessageCount",
    "UnreadCount",
    "ActiveWorkCount",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "UserName",
    "EmployeeId",
    "FolderId",
    "VesselId",
    "DockId",
    "ObjectiveId",
    "CaptainId",
    "CliPermissionPolicy",
    "CliPermission",
    "HarborId",
    "WorkingDirectory",
    "SummaryText",
    "SummaryUtc",
    "LastMessageUtc",
    "ActiveTurnId",
)


@_attrs_define
class Conversation:
    """
    Attributes:
        id (str):
        folder_position (int):
        selected_playbooks (list[SelectedPlaybook]):
        shared (bool):
        title (str):
        pinned (bool):
        archived (bool):
        message_count (int):
        unread_count (int):
        active_work_count (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        user_name (None | str | Unset):
        employee_id (None | str | Unset):
        folder_id (None | str | Unset):
        vessel_id (None | str | Unset):
        dock_id (None | str | Unset):
        objective_id (None | str | Unset):
        captain_id (None | str | Unset):
        cli_permission_policy (CliPermissionPolicyEnum | None | Unset):
        cli_permission (CliPermissionResolution | None | Unset):
        harbor_id (None | str | Unset):
        working_directory (None | str | Unset):
        summary_text (None | str | Unset):
        summary_utc (datetime.datetime | None | Unset):
        last_message_utc (datetime.datetime | None | Unset):
        active_turn_id (None | str | Unset):
    """

    id: str
    folder_position: int
    selected_playbooks: list[SelectedPlaybook]
    shared: bool
    title: str
    pinned: bool
    archived: bool
    message_count: int
    unread_count: int
    active_work_count: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    user_name: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    folder_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    dock_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    cli_permission_policy: CliPermissionPolicyEnum | None | Unset = UNSET
    cli_permission: CliPermissionResolution | None | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    working_directory: None | str | Unset = UNSET
    summary_text: None | str | Unset = UNSET
    summary_utc: datetime.datetime | None | Unset = UNSET
    last_message_utc: datetime.datetime | None | Unset = UNSET
    active_turn_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.cli_permission_resolution import CliPermissionResolution  # noqa: PLC0415

        id = self.id

        folder_position = self.folder_position

        selected_playbooks = []
        for selected_playbooks_item_data in self.selected_playbooks:
            selected_playbooks_item = selected_playbooks_item_data.to_dict()
            selected_playbooks.append(selected_playbooks_item)

        shared = self.shared

        title = self.title

        pinned = self.pinned

        archived = self.archived

        message_count = self.message_count

        unread_count = self.unread_count

        active_work_count = self.active_work_count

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

        user_name: None | str | Unset
        if isinstance(self.user_name, Unset):
            user_name = UNSET
        else:
            user_name = self.user_name

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        folder_id: None | str | Unset
        if isinstance(self.folder_id, Unset):
            folder_id = UNSET
        else:
            folder_id = self.folder_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        dock_id: None | str | Unset
        if isinstance(self.dock_id, Unset):
            dock_id = UNSET
        else:
            dock_id = self.dock_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        cli_permission_policy: None | str | Unset
        if isinstance(self.cli_permission_policy, Unset):
            cli_permission_policy = UNSET
        elif isinstance(self.cli_permission_policy, CliPermissionPolicyEnum):
            cli_permission_policy = self.cli_permission_policy.value
        else:
            cli_permission_policy = self.cli_permission_policy

        cli_permission: dict[str, Any] | None | Unset
        if isinstance(self.cli_permission, Unset):
            cli_permission = UNSET
        elif isinstance(self.cli_permission, CliPermissionResolution):
            cli_permission = self.cli_permission.to_dict()
        else:
            cli_permission = self.cli_permission

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        working_directory: None | str | Unset
        if isinstance(self.working_directory, Unset):
            working_directory = UNSET
        else:
            working_directory = self.working_directory

        summary_text: None | str | Unset
        if isinstance(self.summary_text, Unset):
            summary_text = UNSET
        else:
            summary_text = self.summary_text

        summary_utc: None | str | Unset
        if isinstance(self.summary_utc, Unset):
            summary_utc = UNSET
        elif isinstance(self.summary_utc, datetime.datetime):
            summary_utc = utc_text(self.summary_utc)
        else:
            summary_utc = self.summary_utc

        last_message_utc: None | str | Unset
        if isinstance(self.last_message_utc, Unset):
            last_message_utc = UNSET
        elif isinstance(self.last_message_utc, datetime.datetime):
            last_message_utc = utc_text(self.last_message_utc)
        else:
            last_message_utc = self.last_message_utc

        active_turn_id: None | str | Unset
        if isinstance(self.active_turn_id, Unset):
            active_turn_id = UNSET
        else:
            active_turn_id = self.active_turn_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "FolderPosition": folder_position,
                "SelectedPlaybooks": selected_playbooks,
                "Shared": shared,
                "Title": title,
                "Pinned": pinned,
                "Archived": archived,
                "MessageCount": message_count,
                "UnreadCount": unread_count,
                "ActiveWorkCount": active_work_count,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if user_name is not UNSET:
            field_dict["UserName"] = user_name
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if folder_id is not UNSET:
            field_dict["FolderId"] = folder_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if dock_id is not UNSET:
            field_dict["DockId"] = dock_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if cli_permission_policy is not UNSET:
            field_dict["CliPermissionPolicy"] = cli_permission_policy
        if cli_permission is not UNSET:
            field_dict["CliPermission"] = cli_permission
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if working_directory is not UNSET:
            field_dict["WorkingDirectory"] = working_directory
        if summary_text is not UNSET:
            field_dict["SummaryText"] = summary_text
        if summary_utc is not UNSET:
            field_dict["SummaryUtc"] = summary_utc
        if last_message_utc is not UNSET:
            field_dict["LastMessageUtc"] = last_message_utc
        if active_turn_id is not UNSET:
            field_dict["ActiveTurnId"] = active_turn_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.cli_permission_resolution import CliPermissionResolution  # noqa: PLC0415
        from ..models.selected_playbook import SelectedPlaybook  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        folder_position = d.pop("FolderPosition")

        selected_playbooks = []
        _selected_playbooks = d.pop("SelectedPlaybooks")
        for selected_playbooks_item_data in _selected_playbooks:
            selected_playbooks_item = SelectedPlaybook.from_dict(selected_playbooks_item_data)

            selected_playbooks.append(selected_playbooks_item)

        shared = d.pop("Shared")

        title = d.pop("Title")

        pinned = d.pop("Pinned")

        archived = d.pop("Archived")

        message_count = d.pop("MessageCount")

        unread_count = d.pop("UnreadCount")

        active_work_count = d.pop("ActiveWorkCount")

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

        def _parse_user_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_name = _parse_user_name(d.pop("UserName", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_folder_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        folder_id = _parse_folder_id(d.pop("FolderId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_dock_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_id = _parse_dock_id(d.pop("DockId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_cli_permission_policy(data: object) -> CliPermissionPolicyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                cli_permission_policy_type_0 = CliPermissionPolicyEnum(data)

                return cli_permission_policy_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CliPermissionPolicyEnum | None | Unset, data)

        cli_permission_policy = _parse_cli_permission_policy(d.pop("CliPermissionPolicy", UNSET))

        def _parse_cli_permission(data: object) -> CliPermissionResolution | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                cli_permission_type_0 = CliPermissionResolution.from_dict(data)

                return cli_permission_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CliPermissionResolution | None | Unset, data)

        cli_permission = _parse_cli_permission(d.pop("CliPermission", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_working_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        working_directory = _parse_working_directory(d.pop("WorkingDirectory", UNSET))

        def _parse_summary_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary_text = _parse_summary_text(d.pop("SummaryText", UNSET))

        def _parse_summary_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                summary_utc_type_0 = datetime.datetime.fromisoformat(data)

                return summary_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        summary_utc = _parse_summary_utc(d.pop("SummaryUtc", UNSET))

        def _parse_last_message_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_message_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_message_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_message_utc = _parse_last_message_utc(d.pop("LastMessageUtc", UNSET))

        def _parse_active_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        active_turn_id = _parse_active_turn_id(d.pop("ActiveTurnId", UNSET))

        conversation = cls(
            id=id,
            folder_position=folder_position,
            selected_playbooks=selected_playbooks,
            shared=shared,
            title=title,
            pinned=pinned,
            archived=archived,
            message_count=message_count,
            unread_count=unread_count,
            active_work_count=active_work_count,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            user_name=user_name,
            employee_id=employee_id,
            folder_id=folder_id,
            vessel_id=vessel_id,
            dock_id=dock_id,
            objective_id=objective_id,
            captain_id=captain_id,
            cli_permission_policy=cli_permission_policy,
            cli_permission=cli_permission,
            harbor_id=harbor_id,
            working_directory=working_directory,
            summary_text=summary_text,
            summary_utc=summary_utc,
            last_message_utc=last_message_utc,
            active_turn_id=active_turn_id,
        )

        conversation.additional_properties = d
        return conversation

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
