from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.cli_permission_policy_enum import CliPermissionPolicyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.selected_playbook_input import SelectedPlaybookInput


T = TypeVar("T", bound="ConversationUpdateRequest")

_WIRE_NAMES = camel_names(
    "Title",
    "CaptainId",
    "CliPermissionPolicy",
    "VesselId",
    "ObjectiveId",
    "SelectedPlaybooks",
    "Shared",
    "Pinned",
    "Archived",
    "HarborId",
    "WorkingDirectory",
)


@_attrs_define
class ConversationUpdateRequest:
    """
    Attributes:
        title (None | str | Unset):
        captain_id (None | str | Unset):
        cli_permission_policy (CliPermissionPolicyEnum | None | Unset):
        vessel_id (None | str | Unset):
        objective_id (None | str | Unset):
        selected_playbooks (list[SelectedPlaybookInput] | None | Unset):
        shared (bool | None | Unset):
        pinned (bool | None | Unset):
        archived (bool | None | Unset):
        harbor_id (None | str | Unset):
        working_directory (None | str | Unset):
    """

    title: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    cli_permission_policy: CliPermissionPolicyEnum | None | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    selected_playbooks: list[SelectedPlaybookInput] | None | Unset = UNSET
    shared: bool | None | Unset = UNSET
    pinned: bool | None | Unset = UNSET
    archived: bool | None | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    working_directory: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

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

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        selected_playbooks: list[dict[str, Any]] | None | Unset
        if isinstance(self.selected_playbooks, Unset):
            selected_playbooks = UNSET
        elif isinstance(self.selected_playbooks, list):
            selected_playbooks = []
            for selected_playbooks_type_0_item_data in self.selected_playbooks:
                selected_playbooks_type_0_item = selected_playbooks_type_0_item_data.to_dict()
                selected_playbooks.append(selected_playbooks_type_0_item)

        else:
            selected_playbooks = self.selected_playbooks

        shared: bool | None | Unset
        if isinstance(self.shared, Unset):
            shared = UNSET
        else:
            shared = self.shared

        pinned: bool | None | Unset
        if isinstance(self.pinned, Unset):
            pinned = UNSET
        else:
            pinned = self.pinned

        archived: bool | None | Unset
        if isinstance(self.archived, Unset):
            archived = UNSET
        else:
            archived = self.archived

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if title is not UNSET:
            field_dict["Title"] = title
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if cli_permission_policy is not UNSET:
            field_dict["CliPermissionPolicy"] = cli_permission_policy
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if selected_playbooks is not UNSET:
            field_dict["SelectedPlaybooks"] = selected_playbooks
        if shared is not UNSET:
            field_dict["Shared"] = shared
        if pinned is not UNSET:
            field_dict["Pinned"] = pinned
        if archived is not UNSET:
            field_dict["Archived"] = archived
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if working_directory is not UNSET:
            field_dict["WorkingDirectory"] = working_directory

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.selected_playbook_input import SelectedPlaybookInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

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

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        def _parse_selected_playbooks(data: object) -> list[SelectedPlaybookInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                selected_playbooks_type_0 = []
                _selected_playbooks_type_0 = data
                for selected_playbooks_type_0_item_data in _selected_playbooks_type_0:
                    selected_playbooks_type_0_item = SelectedPlaybookInput.from_dict(
                        selected_playbooks_type_0_item_data
                    )

                    selected_playbooks_type_0.append(selected_playbooks_type_0_item)

                return selected_playbooks_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[SelectedPlaybookInput] | None | Unset, data)

        selected_playbooks = _parse_selected_playbooks(d.pop("SelectedPlaybooks", UNSET))

        def _parse_shared(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        shared = _parse_shared(d.pop("Shared", UNSET))

        def _parse_pinned(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        pinned = _parse_pinned(d.pop("Pinned", UNSET))

        def _parse_archived(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        archived = _parse_archived(d.pop("Archived", UNSET))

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

        conversation_update_request = cls(
            title=title,
            captain_id=captain_id,
            cli_permission_policy=cli_permission_policy,
            vessel_id=vessel_id,
            objective_id=objective_id,
            selected_playbooks=selected_playbooks,
            shared=shared,
            pinned=pinned,
            archived=archived,
            harbor_id=harbor_id,
            working_directory=working_directory,
        )

        conversation_update_request.additional_properties = d
        return conversation_update_request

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
