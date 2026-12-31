from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.judge_strength_policy_enum import JudgeStrengthPolicyEnum
from ..models.landing_mode_enum import LandingModeEnum
from ..models.voyage_status_enum import VoyageStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.brief_lint_finding import BriefLintFinding
    from ..models.captain_assignment_override import CaptainAssignmentOverride
    from ..models.dispatch_assignment import DispatchAssignment
    from ..models.mission_overlap_warning import MissionOverlapWarning
    from ..models.routing_advice import RoutingAdvice
    from ..models.run_approval_options import RunApprovalOptions
    from ..models.selected_playbook import SelectedPlaybook


T = TypeVar("T", bound="Voyage")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Status",
    "CreatedUtc",
    "LastUpdateUtc",
    "SelectedPlaybooks",
    "CaptainAssignments",
    "IsEvaluation",
    "Hop",
    "LineageDepth",
    "LandingHeld",
    "ApprovalOptions",
    "TenantId",
    "UserId",
    "Description",
    "CompletedUtc",
    "AutoMergePullRequests",
    "LandingMode",
    "SourceConversationId",
    "SourceMessageId",
    "LineageId",
    "RequestedByEmployeeId",
    "AllowedCaptainSetId",
    "JudgeStrength",
    "MaxArchitectSlices",
    "MaxParallelSlices",
    "PipelineId",
    "LastBlackBoxEntryId",
    "OverlapWarnings",
    "BriefLintWarnings",
    "RoutingAdvice",
    "Assigned",
)


@_attrs_define
class Voyage:
    """
    Attributes:
        id (str):
        title (str):
        status (VoyageStatusEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        selected_playbooks (list[SelectedPlaybook]):
        captain_assignments (list[CaptainAssignmentOverride]):
        is_evaluation (bool):
        hop (int):
        lineage_depth (int):
        landing_held (bool):
        approval_options (None | RunApprovalOptions | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        description (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
        auto_merge_pull_requests (bool | None | Unset):
        landing_mode (LandingModeEnum | None | Unset):
        source_conversation_id (None | str | Unset):
        source_message_id (None | str | Unset):
        lineage_id (None | str | Unset):
        requested_by_employee_id (None | str | Unset):
        allowed_captain_set_id (None | str | Unset):
        judge_strength (JudgeStrengthPolicyEnum | None | Unset):
        max_architect_slices (int | None | Unset):
        max_parallel_slices (int | None | Unset):
        pipeline_id (None | str | Unset):
        last_black_box_entry_id (None | str | Unset):
        overlap_warnings (list[MissionOverlapWarning] | None | Unset):
        brief_lint_warnings (list[BriefLintFinding] | None | Unset):
        routing_advice (list[RoutingAdvice] | None | Unset):
        assigned (list[DispatchAssignment] | None | Unset):
    """

    id: str
    title: str
    status: VoyageStatusEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    selected_playbooks: list[SelectedPlaybook]
    captain_assignments: list[CaptainAssignmentOverride]
    is_evaluation: bool
    hop: int
    lineage_depth: int
    landing_held: bool
    approval_options: None | RunApprovalOptions | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    auto_merge_pull_requests: bool | None | Unset = UNSET
    landing_mode: LandingModeEnum | None | Unset = UNSET
    source_conversation_id: None | str | Unset = UNSET
    source_message_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    requested_by_employee_id: None | str | Unset = UNSET
    allowed_captain_set_id: None | str | Unset = UNSET
    judge_strength: JudgeStrengthPolicyEnum | None | Unset = UNSET
    max_architect_slices: int | None | Unset = UNSET
    max_parallel_slices: int | None | Unset = UNSET
    pipeline_id: None | str | Unset = UNSET
    last_black_box_entry_id: None | str | Unset = UNSET
    overlap_warnings: list[MissionOverlapWarning] | None | Unset = UNSET
    brief_lint_warnings: list[BriefLintFinding] | None | Unset = UNSET
    routing_advice: list[RoutingAdvice] | None | Unset = UNSET
    assigned: list[DispatchAssignment] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.run_approval_options import RunApprovalOptions  # noqa: PLC0415

        id = self.id

        title = self.title

        status = self.status.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        selected_playbooks = []
        for selected_playbooks_item_data in self.selected_playbooks:
            selected_playbooks_item = selected_playbooks_item_data.to_dict()
            selected_playbooks.append(selected_playbooks_item)

        captain_assignments = []
        for captain_assignments_item_data in self.captain_assignments:
            captain_assignments_item = captain_assignments_item_data.to_dict()
            captain_assignments.append(captain_assignments_item)

        is_evaluation = self.is_evaluation

        hop = self.hop

        lineage_depth = self.lineage_depth

        landing_held = self.landing_held

        approval_options: dict[str, Any] | None | Unset
        if isinstance(self.approval_options, Unset):
            approval_options = UNSET
        elif isinstance(self.approval_options, RunApprovalOptions):
            approval_options = self.approval_options.to_dict()
        else:
            approval_options = self.approval_options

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

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        auto_merge_pull_requests: bool | None | Unset
        if isinstance(self.auto_merge_pull_requests, Unset):
            auto_merge_pull_requests = UNSET
        else:
            auto_merge_pull_requests = self.auto_merge_pull_requests

        landing_mode: None | str | Unset
        if isinstance(self.landing_mode, Unset):
            landing_mode = UNSET
        elif isinstance(self.landing_mode, LandingModeEnum):
            landing_mode = self.landing_mode.value
        else:
            landing_mode = self.landing_mode

        source_conversation_id: None | str | Unset
        if isinstance(self.source_conversation_id, Unset):
            source_conversation_id = UNSET
        else:
            source_conversation_id = self.source_conversation_id

        source_message_id: None | str | Unset
        if isinstance(self.source_message_id, Unset):
            source_message_id = UNSET
        else:
            source_message_id = self.source_message_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        requested_by_employee_id: None | str | Unset
        if isinstance(self.requested_by_employee_id, Unset):
            requested_by_employee_id = UNSET
        else:
            requested_by_employee_id = self.requested_by_employee_id

        allowed_captain_set_id: None | str | Unset
        if isinstance(self.allowed_captain_set_id, Unset):
            allowed_captain_set_id = UNSET
        else:
            allowed_captain_set_id = self.allowed_captain_set_id

        judge_strength: None | str | Unset
        if isinstance(self.judge_strength, Unset):
            judge_strength = UNSET
        elif isinstance(self.judge_strength, JudgeStrengthPolicyEnum):
            judge_strength = self.judge_strength.value
        else:
            judge_strength = self.judge_strength

        max_architect_slices: int | None | Unset
        if isinstance(self.max_architect_slices, Unset):
            max_architect_slices = UNSET
        else:
            max_architect_slices = self.max_architect_slices

        max_parallel_slices: int | None | Unset
        if isinstance(self.max_parallel_slices, Unset):
            max_parallel_slices = UNSET
        else:
            max_parallel_slices = self.max_parallel_slices

        pipeline_id: None | str | Unset
        if isinstance(self.pipeline_id, Unset):
            pipeline_id = UNSET
        else:
            pipeline_id = self.pipeline_id

        last_black_box_entry_id: None | str | Unset
        if isinstance(self.last_black_box_entry_id, Unset):
            last_black_box_entry_id = UNSET
        else:
            last_black_box_entry_id = self.last_black_box_entry_id

        overlap_warnings: list[dict[str, Any]] | None | Unset
        if isinstance(self.overlap_warnings, Unset):
            overlap_warnings = UNSET
        elif isinstance(self.overlap_warnings, list):
            overlap_warnings = []
            for overlap_warnings_type_0_item_data in self.overlap_warnings:
                overlap_warnings_type_0_item = overlap_warnings_type_0_item_data.to_dict()
                overlap_warnings.append(overlap_warnings_type_0_item)

        else:
            overlap_warnings = self.overlap_warnings

        brief_lint_warnings: list[dict[str, Any]] | None | Unset
        if isinstance(self.brief_lint_warnings, Unset):
            brief_lint_warnings = UNSET
        elif isinstance(self.brief_lint_warnings, list):
            brief_lint_warnings = []
            for brief_lint_warnings_type_0_item_data in self.brief_lint_warnings:
                brief_lint_warnings_type_0_item = brief_lint_warnings_type_0_item_data.to_dict()
                brief_lint_warnings.append(brief_lint_warnings_type_0_item)

        else:
            brief_lint_warnings = self.brief_lint_warnings

        routing_advice: list[dict[str, Any]] | None | Unset
        if isinstance(self.routing_advice, Unset):
            routing_advice = UNSET
        elif isinstance(self.routing_advice, list):
            routing_advice = []
            for routing_advice_type_0_item_data in self.routing_advice:
                routing_advice_type_0_item = routing_advice_type_0_item_data.to_dict()
                routing_advice.append(routing_advice_type_0_item)

        else:
            routing_advice = self.routing_advice

        assigned: list[dict[str, Any]] | None | Unset
        if isinstance(self.assigned, Unset):
            assigned = UNSET
        elif isinstance(self.assigned, list):
            assigned = []
            for assigned_type_0_item_data in self.assigned:
                assigned_type_0_item = assigned_type_0_item_data.to_dict()
                assigned.append(assigned_type_0_item)

        else:
            assigned = self.assigned

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Status": status,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "SelectedPlaybooks": selected_playbooks,
                "CaptainAssignments": captain_assignments,
                "IsEvaluation": is_evaluation,
                "Hop": hop,
                "LineageDepth": lineage_depth,
                "LandingHeld": landing_held,
            }
        )
        if approval_options is not UNSET:
            field_dict["ApprovalOptions"] = approval_options
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if description is not UNSET:
            field_dict["Description"] = description
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if auto_merge_pull_requests is not UNSET:
            field_dict["AutoMergePullRequests"] = auto_merge_pull_requests
        if landing_mode is not UNSET:
            field_dict["LandingMode"] = landing_mode
        if source_conversation_id is not UNSET:
            field_dict["SourceConversationId"] = source_conversation_id
        if source_message_id is not UNSET:
            field_dict["SourceMessageId"] = source_message_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if requested_by_employee_id is not UNSET:
            field_dict["RequestedByEmployeeId"] = requested_by_employee_id
        if allowed_captain_set_id is not UNSET:
            field_dict["AllowedCaptainSetId"] = allowed_captain_set_id
        if judge_strength is not UNSET:
            field_dict["JudgeStrength"] = judge_strength
        if max_architect_slices is not UNSET:
            field_dict["MaxArchitectSlices"] = max_architect_slices
        if max_parallel_slices is not UNSET:
            field_dict["MaxParallelSlices"] = max_parallel_slices
        if pipeline_id is not UNSET:
            field_dict["PipelineId"] = pipeline_id
        if last_black_box_entry_id is not UNSET:
            field_dict["LastBlackBoxEntryId"] = last_black_box_entry_id
        if overlap_warnings is not UNSET:
            field_dict["OverlapWarnings"] = overlap_warnings
        if brief_lint_warnings is not UNSET:
            field_dict["BriefLintWarnings"] = brief_lint_warnings
        if routing_advice is not UNSET:
            field_dict["RoutingAdvice"] = routing_advice
        if assigned is not UNSET:
            field_dict["Assigned"] = assigned

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.brief_lint_finding import BriefLintFinding  # noqa: PLC0415
        from ..models.captain_assignment_override import CaptainAssignmentOverride  # noqa: PLC0415
        from ..models.dispatch_assignment import DispatchAssignment  # noqa: PLC0415
        from ..models.mission_overlap_warning import MissionOverlapWarning  # noqa: PLC0415
        from ..models.routing_advice import RoutingAdvice  # noqa: PLC0415
        from ..models.run_approval_options import RunApprovalOptions  # noqa: PLC0415
        from ..models.selected_playbook import SelectedPlaybook  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        status = VoyageStatusEnum(d.pop("Status"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        selected_playbooks = []
        _selected_playbooks = d.pop("SelectedPlaybooks")
        for selected_playbooks_item_data in _selected_playbooks:
            selected_playbooks_item = SelectedPlaybook.from_dict(selected_playbooks_item_data)

            selected_playbooks.append(selected_playbooks_item)

        captain_assignments = []
        _captain_assignments = d.pop("CaptainAssignments")
        for captain_assignments_item_data in _captain_assignments:
            captain_assignments_item = CaptainAssignmentOverride.from_dict(captain_assignments_item_data)

            captain_assignments.append(captain_assignments_item)

        is_evaluation = d.pop("IsEvaluation")

        hop = d.pop("Hop")

        lineage_depth = d.pop("LineageDepth")

        landing_held = d.pop("LandingHeld")

        def _parse_approval_options(data: object) -> None | RunApprovalOptions | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                approval_options_type_0 = RunApprovalOptions.from_dict(data)

                return approval_options_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RunApprovalOptions | Unset, data)

        approval_options = _parse_approval_options(d.pop("ApprovalOptions", UNSET))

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

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        def _parse_auto_merge_pull_requests(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        auto_merge_pull_requests = _parse_auto_merge_pull_requests(d.pop("AutoMergePullRequests", UNSET))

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

        def _parse_source_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_conversation_id = _parse_source_conversation_id(d.pop("SourceConversationId", UNSET))

        def _parse_source_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_message_id = _parse_source_message_id(d.pop("SourceMessageId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_requested_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_by_employee_id = _parse_requested_by_employee_id(d.pop("RequestedByEmployeeId", UNSET))

        def _parse_allowed_captain_set_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        allowed_captain_set_id = _parse_allowed_captain_set_id(d.pop("AllowedCaptainSetId", UNSET))

        def _parse_judge_strength(data: object) -> JudgeStrengthPolicyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                judge_strength_type_0 = JudgeStrengthPolicyEnum(data)

                return judge_strength_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(JudgeStrengthPolicyEnum | None | Unset, data)

        judge_strength = _parse_judge_strength(d.pop("JudgeStrength", UNSET))

        def _parse_max_architect_slices(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_architect_slices = _parse_max_architect_slices(d.pop("MaxArchitectSlices", UNSET))

        def _parse_max_parallel_slices(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_parallel_slices = _parse_max_parallel_slices(d.pop("MaxParallelSlices", UNSET))

        def _parse_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_id = _parse_pipeline_id(d.pop("PipelineId", UNSET))

        def _parse_last_black_box_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_black_box_entry_id = _parse_last_black_box_entry_id(d.pop("LastBlackBoxEntryId", UNSET))

        def _parse_overlap_warnings(data: object) -> list[MissionOverlapWarning] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                overlap_warnings_type_0 = []
                _overlap_warnings_type_0 = data
                for overlap_warnings_type_0_item_data in _overlap_warnings_type_0:
                    overlap_warnings_type_0_item = MissionOverlapWarning.from_dict(overlap_warnings_type_0_item_data)

                    overlap_warnings_type_0.append(overlap_warnings_type_0_item)

                return overlap_warnings_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[MissionOverlapWarning] | None | Unset, data)

        overlap_warnings = _parse_overlap_warnings(d.pop("OverlapWarnings", UNSET))

        def _parse_brief_lint_warnings(data: object) -> list[BriefLintFinding] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                brief_lint_warnings_type_0 = []
                _brief_lint_warnings_type_0 = data
                for brief_lint_warnings_type_0_item_data in _brief_lint_warnings_type_0:
                    brief_lint_warnings_type_0_item = BriefLintFinding.from_dict(brief_lint_warnings_type_0_item_data)

                    brief_lint_warnings_type_0.append(brief_lint_warnings_type_0_item)

                return brief_lint_warnings_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[BriefLintFinding] | None | Unset, data)

        brief_lint_warnings = _parse_brief_lint_warnings(d.pop("BriefLintWarnings", UNSET))

        def _parse_routing_advice(data: object) -> list[RoutingAdvice] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                routing_advice_type_0 = []
                _routing_advice_type_0 = data
                for routing_advice_type_0_item_data in _routing_advice_type_0:
                    routing_advice_type_0_item = RoutingAdvice.from_dict(routing_advice_type_0_item_data)

                    routing_advice_type_0.append(routing_advice_type_0_item)

                return routing_advice_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[RoutingAdvice] | None | Unset, data)

        routing_advice = _parse_routing_advice(d.pop("RoutingAdvice", UNSET))

        def _parse_assigned(data: object) -> list[DispatchAssignment] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                assigned_type_0 = []
                _assigned_type_0 = data
                for assigned_type_0_item_data in _assigned_type_0:
                    assigned_type_0_item = DispatchAssignment.from_dict(assigned_type_0_item_data)

                    assigned_type_0.append(assigned_type_0_item)

                return assigned_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[DispatchAssignment] | None | Unset, data)

        assigned = _parse_assigned(d.pop("Assigned", UNSET))

        voyage = cls(
            id=id,
            title=title,
            status=status,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            selected_playbooks=selected_playbooks,
            captain_assignments=captain_assignments,
            is_evaluation=is_evaluation,
            hop=hop,
            lineage_depth=lineage_depth,
            landing_held=landing_held,
            approval_options=approval_options,
            tenant_id=tenant_id,
            user_id=user_id,
            description=description,
            completed_utc=completed_utc,
            auto_merge_pull_requests=auto_merge_pull_requests,
            landing_mode=landing_mode,
            source_conversation_id=source_conversation_id,
            source_message_id=source_message_id,
            lineage_id=lineage_id,
            requested_by_employee_id=requested_by_employee_id,
            allowed_captain_set_id=allowed_captain_set_id,
            judge_strength=judge_strength,
            max_architect_slices=max_architect_slices,
            max_parallel_slices=max_parallel_slices,
            pipeline_id=pipeline_id,
            last_black_box_entry_id=last_black_box_entry_id,
            overlap_warnings=overlap_warnings,
            brief_lint_warnings=brief_lint_warnings,
            routing_advice=routing_advice,
            assigned=assigned,
        )

        voyage.additional_properties = d
        return voyage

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
