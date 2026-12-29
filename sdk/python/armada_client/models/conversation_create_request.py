from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.selected_playbook_input import SelectedPlaybookInput


T = TypeVar("T", bound="ConversationCreateRequest")

_WIRE_NAMES = camel_names(
    "Title",
    "EmployeeId",
    "FolderId",
    "VesselId",
    "ObjectiveId",
    "SelectedPlaybooks",
    "Shared",
    "CaptainId",
    "HarborId",
    "WorkingDirectory",
)


@_attrs_define
class ConversationCreateRequest:
    """
    Attributes:
        title (None | str | Unset):
        employee_id (None | str | Unset):
        folder_id (None | str | Unset):
        vessel_id (None | str | Unset):
        objective_id (None | str | Unset):
        selected_playbooks (list[SelectedPlaybookInput] | None | Unset):
        shared (bool | None | Unset):
        captain_id (None | str | Unset):
        harbor_id (None | str | Unset):
        working_directory (None | str | Unset):
    """

    title: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    folder_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    selected_playbooks: list[SelectedPlaybookInput] | None | Unset = UNSET
    shared: bool | None | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    working_directory: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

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

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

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
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if folder_id is not UNSET:
            field_dict["FolderId"] = folder_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if selected_playbooks is not UNSET:
            field_dict["SelectedPlaybooks"] = selected_playbooks
        if shared is not UNSET:
            field_dict["Shared"] = shared
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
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

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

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

        conversation_create_request = cls(
            title=title,
            employee_id=employee_id,
            folder_id=folder_id,
            vessel_id=vessel_id,
            objective_id=objective_id,
            selected_playbooks=selected_playbooks,
            shared=shared,
            captain_id=captain_id,
            harbor_id=harbor_id,
            working_directory=working_directory,
        )

        conversation_create_request.additional_properties = d
        return conversation_create_request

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
