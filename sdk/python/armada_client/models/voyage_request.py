from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.landing_mode_enum import LandingModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_assignment_override_input import CaptainAssignmentOverrideInput
    from ..models.captain_target_input import CaptainTargetInput
    from ..models.mission_request import MissionRequest
    from ..models.run_approval_options_input import RunApprovalOptionsInput
    from ..models.selected_playbook_input import SelectedPlaybookInput


T = TypeVar("T", bound="VoyageRequest")

_WIRE_NAMES = camel_names(
    "ApprovalOptions",
    "Title",
    "Description",
    "VesselId",
    "PipelineId",
    "Pipeline",
    "Missions",
    "SelectedPlaybooks",
    "ObjectiveId",
    "CaptainAssignments",
    "CaptainTarget",
    "LandingMode",
    "IsEvaluation",
    "Draft",
)


@_attrs_define
class VoyageRequest:
    """
    Attributes:
        approval_options (None | RunApprovalOptionsInput | Unset):
        title (str | Unset):
        description (str | Unset):
        vessel_id (str | Unset):
        pipeline_id (None | str | Unset):
        pipeline (None | str | Unset):
        missions (list[MissionRequest] | Unset):
        selected_playbooks (list[SelectedPlaybookInput] | Unset):
        objective_id (None | str | Unset):
        captain_assignments (list[CaptainAssignmentOverrideInput] | None | Unset):
        captain_target (CaptainTargetInput | None | Unset):
        landing_mode (LandingModeEnum | None | Unset):
        is_evaluation (bool | Unset):
        draft (bool | Unset):
    """

    approval_options: None | RunApprovalOptionsInput | Unset = UNSET
    title: str | Unset = UNSET
    description: str | Unset = UNSET
    vessel_id: str | Unset = UNSET
    pipeline_id: None | str | Unset = UNSET
    pipeline: None | str | Unset = UNSET
    missions: list[MissionRequest] | Unset = UNSET
    selected_playbooks: list[SelectedPlaybookInput] | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    captain_assignments: list[CaptainAssignmentOverrideInput] | None | Unset = UNSET
    captain_target: CaptainTargetInput | None | Unset = UNSET
    landing_mode: LandingModeEnum | None | Unset = UNSET
    is_evaluation: bool | Unset = UNSET
    draft: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415
        from ..models.run_approval_options_input import RunApprovalOptionsInput  # noqa: PLC0415

        approval_options: dict[str, Any] | None | Unset
        if isinstance(self.approval_options, Unset):
            approval_options = UNSET
        elif isinstance(self.approval_options, RunApprovalOptionsInput):
            approval_options = self.approval_options.to_dict()
        else:
            approval_options = self.approval_options

        title = self.title

        description = self.description

        vessel_id = self.vessel_id

        pipeline_id: None | str | Unset
        if isinstance(self.pipeline_id, Unset):
            pipeline_id = UNSET
        else:
            pipeline_id = self.pipeline_id

        pipeline: None | str | Unset
        if isinstance(self.pipeline, Unset):
            pipeline = UNSET
        else:
            pipeline = self.pipeline

        missions: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.missions, Unset):
            missions = []
            for missions_item_data in self.missions:
                missions_item = missions_item_data.to_dict()
                missions.append(missions_item)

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

        captain_assignments: list[dict[str, Any]] | None | Unset
        if isinstance(self.captain_assignments, Unset):
            captain_assignments = UNSET
        elif isinstance(self.captain_assignments, list):
            captain_assignments = []
            for captain_assignments_type_0_item_data in self.captain_assignments:
                captain_assignments_type_0_item = captain_assignments_type_0_item_data.to_dict()
                captain_assignments.append(captain_assignments_type_0_item)

        else:
            captain_assignments = self.captain_assignments

        captain_target: dict[str, Any] | None | Unset
        if isinstance(self.captain_target, Unset):
            captain_target = UNSET
        elif isinstance(self.captain_target, CaptainTargetInput):
            captain_target = self.captain_target.to_dict()
        else:
            captain_target = self.captain_target

        landing_mode: None | str | Unset
        if isinstance(self.landing_mode, Unset):
            landing_mode = UNSET
        elif isinstance(self.landing_mode, LandingModeEnum):
            landing_mode = self.landing_mode.value
        else:
            landing_mode = self.landing_mode

        is_evaluation = self.is_evaluation

        draft = self.draft

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if approval_options is not UNSET:
            field_dict["ApprovalOptions"] = approval_options
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if pipeline_id is not UNSET:
            field_dict["PipelineId"] = pipeline_id
        if pipeline is not UNSET:
            field_dict["Pipeline"] = pipeline
        if missions is not UNSET:
            field_dict["Missions"] = missions
        if selected_playbooks is not UNSET:
            field_dict["SelectedPlaybooks"] = selected_playbooks
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if captain_assignments is not UNSET:
            field_dict["CaptainAssignments"] = captain_assignments
        if captain_target is not UNSET:
            field_dict["CaptainTarget"] = captain_target
        if landing_mode is not UNSET:
            field_dict["LandingMode"] = landing_mode
        if is_evaluation is not UNSET:
            field_dict["IsEvaluation"] = is_evaluation
        if draft is not UNSET:
            field_dict["Draft"] = draft

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_assignment_override_input import CaptainAssignmentOverrideInput  # noqa: PLC0415
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415
        from ..models.mission_request import MissionRequest  # noqa: PLC0415
        from ..models.run_approval_options_input import RunApprovalOptionsInput  # noqa: PLC0415
        from ..models.selected_playbook_input import SelectedPlaybookInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_approval_options(data: object) -> None | RunApprovalOptionsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                approval_options_type_0 = RunApprovalOptionsInput.from_dict(data)

                return approval_options_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RunApprovalOptionsInput | Unset, data)

        approval_options = _parse_approval_options(d.pop("ApprovalOptions", UNSET))

        title = d.pop("Title", UNSET)

        description = d.pop("Description", UNSET)

        vessel_id = d.pop("VesselId", UNSET)

        def _parse_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_id = _parse_pipeline_id(d.pop("PipelineId", UNSET))

        def _parse_pipeline(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline = _parse_pipeline(d.pop("Pipeline", UNSET))

        _missions = d.pop("Missions", UNSET)
        missions: list[MissionRequest] | Unset = UNSET
        if _missions is not UNSET:
            missions = []
            for missions_item_data in _missions:
                missions_item = MissionRequest.from_dict(missions_item_data)

                missions.append(missions_item)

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

        def _parse_captain_assignments(data: object) -> list[CaptainAssignmentOverrideInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                captain_assignments_type_0 = []
                _captain_assignments_type_0 = data
                for captain_assignments_type_0_item_data in _captain_assignments_type_0:
                    captain_assignments_type_0_item = CaptainAssignmentOverrideInput.from_dict(
                        captain_assignments_type_0_item_data
                    )

                    captain_assignments_type_0.append(captain_assignments_type_0_item)

                return captain_assignments_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[CaptainAssignmentOverrideInput] | None | Unset, data)

        captain_assignments = _parse_captain_assignments(d.pop("CaptainAssignments", UNSET))

        def _parse_captain_target(data: object) -> CaptainTargetInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_target_type_0 = CaptainTargetInput.from_dict(data)

                return captain_target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetInput | None | Unset, data)

        captain_target = _parse_captain_target(d.pop("CaptainTarget", UNSET))

        def _parse_landing_mode(data: object) -> LandingModeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                landing_mode_type_0 = LandingModeEnum(data)

                return landing_mode_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(LandingModeEnum | None | Unset, data)

        landing_mode = _parse_landing_mode(d.pop("LandingMode", UNSET))

        is_evaluation = d.pop("IsEvaluation", UNSET)

        draft = d.pop("Draft", UNSET)

        voyage_request = cls(
            approval_options=approval_options,
            title=title,
            description=description,
            vessel_id=vessel_id,
            pipeline_id=pipeline_id,
            pipeline=pipeline,
            missions=missions,
            selected_playbooks=selected_playbooks,
            objective_id=objective_id,
            captain_assignments=captain_assignments,
            captain_target=captain_target,
            landing_mode=landing_mode,
            is_evaluation=is_evaluation,
            draft=draft,
        )

        voyage_request.additional_properties = d
        return voyage_request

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
