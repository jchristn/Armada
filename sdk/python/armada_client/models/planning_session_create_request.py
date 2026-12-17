from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.selected_playbook_input import SelectedPlaybookInput


T = TypeVar("T", bound="PlanningSessionCreateRequest")

_WIRE_NAMES = camel_names(
    "Title",
    "CaptainId",
    "VesselId",
    "FleetId",
    "PipelineId",
    "SelectedPlaybooks",
    "ObjectiveId",
    "HarborId",
)


@_attrs_define
class PlanningSessionCreateRequest:
    """
    Attributes:
        title (None | str | Unset):
        captain_id (str | Unset):
        vessel_id (str | Unset):
        fleet_id (None | str | Unset):
        pipeline_id (None | str | Unset):
        selected_playbooks (list[SelectedPlaybookInput] | Unset):
        objective_id (None | str | Unset):
        harbor_id (None | str | Unset):
    """

    title: None | str | Unset = UNSET
    captain_id: str | Unset = UNSET
    vessel_id: str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    pipeline_id: None | str | Unset = UNSET
    selected_playbooks: list[SelectedPlaybookInput] | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        captain_id = self.captain_id

        vessel_id = self.vessel_id

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        pipeline_id: None | str | Unset
        if isinstance(self.pipeline_id, Unset):
            pipeline_id = UNSET
        else:
            pipeline_id = self.pipeline_id

        selected_playbooks: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.selected_playbooks, Unset):
            selected_playbooks = []
            for selected_playbooks_item_data in self.selected_playbooks:
                selected_playbooks_item = selected_playbooks_item_data.to_dict()
                selected_playbooks.append(selected_playbooks_item)

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if title is not UNSET:
            field_dict["Title"] = title
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if pipeline_id is not UNSET:
            field_dict["PipelineId"] = pipeline_id
        if selected_playbooks is not UNSET:
            field_dict["SelectedPlaybooks"] = selected_playbooks
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id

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

        captain_id = d.pop("CaptainId", UNSET)

        vessel_id = d.pop("VesselId", UNSET)

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_id = _parse_pipeline_id(d.pop("PipelineId", UNSET))

        _selected_playbooks = d.pop("SelectedPlaybooks", UNSET)
        selected_playbooks: list[SelectedPlaybookInput] | Unset = UNSET
        if _selected_playbooks is not UNSET:
            selected_playbooks = []
            for selected_playbooks_item_data in _selected_playbooks:
                selected_playbooks_item = SelectedPlaybookInput.from_dict(selected_playbooks_item_data)

                selected_playbooks.append(selected_playbooks_item)

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        planning_session_create_request = cls(
            title=title,
            captain_id=captain_id,
            vessel_id=vessel_id,
            fleet_id=fleet_id,
            pipeline_id=pipeline_id,
            selected_playbooks=selected_playbooks,
            objective_id=objective_id,
            harbor_id=harbor_id,
        )

        planning_session_create_request.additional_properties = d
        return planning_session_create_request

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
