from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_subject_type_enum import BlackBoxSubjectTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxSubject")

_WIRE_NAMES = camel_names(
    "SubjectType",
    "Attempt",
    "IsRescue",
    "TenantId",
    "UserId",
    "MissionId",
    "VoyageId",
    "Title",
    "VoyageTitle",
    "VesselId",
    "VesselName",
    "VesselRepoUrl",
    "VesselDefaultBranch",
    "FleetId",
    "CaptainId",
    "CaptainName",
    "CaptainRuntime",
    "CaptainModel",
    "ModelEndpointId",
    "EmployeeName",
    "PipelineStage",
    "HarborId",
    "HarborName",
    "DockId",
    "MergeEntryId",
    "IncidentId",
    "StageOutcomeId",
    "ParentMissionId",
    "RescueOfMissionId",
    "BranchName",
    "RedispatchAttempts",
    "OutputRepairAttempts",
    "NoOpRedispatchAttempts",
    "ModelTimeoutRecoveries",
    "ProcessExitRecoveries",
    "AdmiralRestartRecoveries",
    "HostLostRecoveries",
    "RescueChain",
)


@_attrs_define
class BlackBoxSubject:
    """
    Attributes:
        subject_type (BlackBoxSubjectTypeEnum):
        attempt (int):
        is_rescue (bool):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        title (None | str | Unset):
        voyage_title (None | str | Unset):
        vessel_id (None | str | Unset):
        vessel_name (None | str | Unset):
        vessel_repo_url (None | str | Unset):
        vessel_default_branch (None | str | Unset):
        fleet_id (None | str | Unset):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        captain_runtime (None | str | Unset):
        captain_model (None | str | Unset):
        model_endpoint_id (None | str | Unset):
        employee_name (None | str | Unset):
        pipeline_stage (None | str | Unset):
        harbor_id (None | str | Unset):
        harbor_name (None | str | Unset):
        dock_id (None | str | Unset):
        merge_entry_id (None | str | Unset):
        incident_id (None | str | Unset):
        stage_outcome_id (None | str | Unset):
        parent_mission_id (None | str | Unset):
        rescue_of_mission_id (None | str | Unset):
        branch_name (None | str | Unset):
        redispatch_attempts (int | None | Unset):
        output_repair_attempts (int | None | Unset):
        no_op_redispatch_attempts (int | None | Unset):
        model_timeout_recoveries (int | None | Unset):
        process_exit_recoveries (int | None | Unset):
        admiral_restart_recoveries (int | None | Unset):
        host_lost_recoveries (int | None | Unset):
        rescue_chain (list[str] | None | Unset):
    """

    subject_type: BlackBoxSubjectTypeEnum
    attempt: int
    is_rescue: bool
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    voyage_title: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    vessel_repo_url: None | str | Unset = UNSET
    vessel_default_branch: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    captain_runtime: None | str | Unset = UNSET
    captain_model: None | str | Unset = UNSET
    model_endpoint_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    pipeline_stage: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    harbor_name: None | str | Unset = UNSET
    dock_id: None | str | Unset = UNSET
    merge_entry_id: None | str | Unset = UNSET
    incident_id: None | str | Unset = UNSET
    stage_outcome_id: None | str | Unset = UNSET
    parent_mission_id: None | str | Unset = UNSET
    rescue_of_mission_id: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    redispatch_attempts: int | None | Unset = UNSET
    output_repair_attempts: int | None | Unset = UNSET
    no_op_redispatch_attempts: int | None | Unset = UNSET
    model_timeout_recoveries: int | None | Unset = UNSET
    process_exit_recoveries: int | None | Unset = UNSET
    admiral_restart_recoveries: int | None | Unset = UNSET
    host_lost_recoveries: int | None | Unset = UNSET
    rescue_chain: list[str] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        subject_type = self.subject_type.value

        attempt = self.attempt

        is_rescue = self.is_rescue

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

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        voyage_title: None | str | Unset
        if isinstance(self.voyage_title, Unset):
            voyage_title = UNSET
        else:
            voyage_title = self.voyage_title

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        vessel_repo_url: None | str | Unset
        if isinstance(self.vessel_repo_url, Unset):
            vessel_repo_url = UNSET
        else:
            vessel_repo_url = self.vessel_repo_url

        vessel_default_branch: None | str | Unset
        if isinstance(self.vessel_default_branch, Unset):
            vessel_default_branch = UNSET
        else:
            vessel_default_branch = self.vessel_default_branch

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        captain_runtime: None | str | Unset
        if isinstance(self.captain_runtime, Unset):
            captain_runtime = UNSET
        else:
            captain_runtime = self.captain_runtime

        captain_model: None | str | Unset
        if isinstance(self.captain_model, Unset):
            captain_model = UNSET
        else:
            captain_model = self.captain_model

        model_endpoint_id: None | str | Unset
        if isinstance(self.model_endpoint_id, Unset):
            model_endpoint_id = UNSET
        else:
            model_endpoint_id = self.model_endpoint_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        pipeline_stage: None | str | Unset
        if isinstance(self.pipeline_stage, Unset):
            pipeline_stage = UNSET
        else:
            pipeline_stage = self.pipeline_stage

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        harbor_name: None | str | Unset
        if isinstance(self.harbor_name, Unset):
            harbor_name = UNSET
        else:
            harbor_name = self.harbor_name

        dock_id: None | str | Unset
        if isinstance(self.dock_id, Unset):
            dock_id = UNSET
        else:
            dock_id = self.dock_id

        merge_entry_id: None | str | Unset
        if isinstance(self.merge_entry_id, Unset):
            merge_entry_id = UNSET
        else:
            merge_entry_id = self.merge_entry_id

        incident_id: None | str | Unset
        if isinstance(self.incident_id, Unset):
            incident_id = UNSET
        else:
            incident_id = self.incident_id

        stage_outcome_id: None | str | Unset
        if isinstance(self.stage_outcome_id, Unset):
            stage_outcome_id = UNSET
        else:
            stage_outcome_id = self.stage_outcome_id

        parent_mission_id: None | str | Unset
        if isinstance(self.parent_mission_id, Unset):
            parent_mission_id = UNSET
        else:
            parent_mission_id = self.parent_mission_id

        rescue_of_mission_id: None | str | Unset
        if isinstance(self.rescue_of_mission_id, Unset):
            rescue_of_mission_id = UNSET
        else:
            rescue_of_mission_id = self.rescue_of_mission_id

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        redispatch_attempts: int | None | Unset
        if isinstance(self.redispatch_attempts, Unset):
            redispatch_attempts = UNSET
        else:
            redispatch_attempts = self.redispatch_attempts

        output_repair_attempts: int | None | Unset
        if isinstance(self.output_repair_attempts, Unset):
            output_repair_attempts = UNSET
        else:
            output_repair_attempts = self.output_repair_attempts

        no_op_redispatch_attempts: int | None | Unset
        if isinstance(self.no_op_redispatch_attempts, Unset):
            no_op_redispatch_attempts = UNSET
        else:
            no_op_redispatch_attempts = self.no_op_redispatch_attempts

        model_timeout_recoveries: int | None | Unset
        if isinstance(self.model_timeout_recoveries, Unset):
            model_timeout_recoveries = UNSET
        else:
            model_timeout_recoveries = self.model_timeout_recoveries

        process_exit_recoveries: int | None | Unset
        if isinstance(self.process_exit_recoveries, Unset):
            process_exit_recoveries = UNSET
        else:
            process_exit_recoveries = self.process_exit_recoveries

        admiral_restart_recoveries: int | None | Unset
        if isinstance(self.admiral_restart_recoveries, Unset):
            admiral_restart_recoveries = UNSET
        else:
            admiral_restart_recoveries = self.admiral_restart_recoveries

        host_lost_recoveries: int | None | Unset
        if isinstance(self.host_lost_recoveries, Unset):
            host_lost_recoveries = UNSET
        else:
            host_lost_recoveries = self.host_lost_recoveries

        rescue_chain: list[str] | None | Unset
        if isinstance(self.rescue_chain, Unset):
            rescue_chain = UNSET
        elif isinstance(self.rescue_chain, list):
            rescue_chain = self.rescue_chain

        else:
            rescue_chain = self.rescue_chain

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SubjectType": subject_type,
                "Attempt": attempt,
                "IsRescue": is_rescue,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if title is not UNSET:
            field_dict["Title"] = title
        if voyage_title is not UNSET:
            field_dict["VoyageTitle"] = voyage_title
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if vessel_repo_url is not UNSET:
            field_dict["VesselRepoUrl"] = vessel_repo_url
        if vessel_default_branch is not UNSET:
            field_dict["VesselDefaultBranch"] = vessel_default_branch
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if captain_runtime is not UNSET:
            field_dict["CaptainRuntime"] = captain_runtime
        if captain_model is not UNSET:
            field_dict["CaptainModel"] = captain_model
        if model_endpoint_id is not UNSET:
            field_dict["ModelEndpointId"] = model_endpoint_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if pipeline_stage is not UNSET:
            field_dict["PipelineStage"] = pipeline_stage
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if harbor_name is not UNSET:
            field_dict["HarborName"] = harbor_name
        if dock_id is not UNSET:
            field_dict["DockId"] = dock_id
        if merge_entry_id is not UNSET:
            field_dict["MergeEntryId"] = merge_entry_id
        if incident_id is not UNSET:
            field_dict["IncidentId"] = incident_id
        if stage_outcome_id is not UNSET:
            field_dict["StageOutcomeId"] = stage_outcome_id
        if parent_mission_id is not UNSET:
            field_dict["ParentMissionId"] = parent_mission_id
        if rescue_of_mission_id is not UNSET:
            field_dict["RescueOfMissionId"] = rescue_of_mission_id
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if redispatch_attempts is not UNSET:
            field_dict["RedispatchAttempts"] = redispatch_attempts
        if output_repair_attempts is not UNSET:
            field_dict["OutputRepairAttempts"] = output_repair_attempts
        if no_op_redispatch_attempts is not UNSET:
            field_dict["NoOpRedispatchAttempts"] = no_op_redispatch_attempts
        if model_timeout_recoveries is not UNSET:
            field_dict["ModelTimeoutRecoveries"] = model_timeout_recoveries
        if process_exit_recoveries is not UNSET:
            field_dict["ProcessExitRecoveries"] = process_exit_recoveries
        if admiral_restart_recoveries is not UNSET:
            field_dict["AdmiralRestartRecoveries"] = admiral_restart_recoveries
        if host_lost_recoveries is not UNSET:
            field_dict["HostLostRecoveries"] = host_lost_recoveries
        if rescue_chain is not UNSET:
            field_dict["RescueChain"] = rescue_chain

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        subject_type = BlackBoxSubjectTypeEnum(d.pop("SubjectType"))

        attempt = d.pop("Attempt")

        is_rescue = d.pop("IsRescue")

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

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_voyage_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_title = _parse_voyage_title(d.pop("VoyageTitle", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_vessel_repo_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_repo_url = _parse_vessel_repo_url(d.pop("VesselRepoUrl", UNSET))

        def _parse_vessel_default_branch(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_default_branch = _parse_vessel_default_branch(d.pop("VesselDefaultBranch", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_captain_runtime(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_runtime = _parse_captain_runtime(d.pop("CaptainRuntime", UNSET))

        def _parse_captain_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_model = _parse_captain_model(d.pop("CaptainModel", UNSET))

        def _parse_model_endpoint_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_endpoint_id = _parse_model_endpoint_id(d.pop("ModelEndpointId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_pipeline_stage(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_stage = _parse_pipeline_stage(d.pop("PipelineStage", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_harbor_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_name = _parse_harbor_name(d.pop("HarborName", UNSET))

        def _parse_dock_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_id = _parse_dock_id(d.pop("DockId", UNSET))

        def _parse_merge_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        merge_entry_id = _parse_merge_entry_id(d.pop("MergeEntryId", UNSET))

        def _parse_incident_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        incident_id = _parse_incident_id(d.pop("IncidentId", UNSET))

        def _parse_stage_outcome_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        stage_outcome_id = _parse_stage_outcome_id(d.pop("StageOutcomeId", UNSET))

        def _parse_parent_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_mission_id = _parse_parent_mission_id(d.pop("ParentMissionId", UNSET))

        def _parse_rescue_of_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rescue_of_mission_id = _parse_rescue_of_mission_id(d.pop("RescueOfMissionId", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_redispatch_attempts(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        redispatch_attempts = _parse_redispatch_attempts(d.pop("RedispatchAttempts", UNSET))

        def _parse_output_repair_attempts(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        output_repair_attempts = _parse_output_repair_attempts(d.pop("OutputRepairAttempts", UNSET))

        def _parse_no_op_redispatch_attempts(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        no_op_redispatch_attempts = _parse_no_op_redispatch_attempts(d.pop("NoOpRedispatchAttempts", UNSET))

        def _parse_model_timeout_recoveries(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        model_timeout_recoveries = _parse_model_timeout_recoveries(d.pop("ModelTimeoutRecoveries", UNSET))

        def _parse_process_exit_recoveries(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        process_exit_recoveries = _parse_process_exit_recoveries(d.pop("ProcessExitRecoveries", UNSET))

        def _parse_admiral_restart_recoveries(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        admiral_restart_recoveries = _parse_admiral_restart_recoveries(d.pop("AdmiralRestartRecoveries", UNSET))

        def _parse_host_lost_recoveries(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        host_lost_recoveries = _parse_host_lost_recoveries(d.pop("HostLostRecoveries", UNSET))

        def _parse_rescue_chain(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                rescue_chain_type_0 = cast(list[str], data)

                return rescue_chain_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        rescue_chain = _parse_rescue_chain(d.pop("RescueChain", UNSET))

        black_box_subject = cls(
            subject_type=subject_type,
            attempt=attempt,
            is_rescue=is_rescue,
            tenant_id=tenant_id,
            user_id=user_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            title=title,
            voyage_title=voyage_title,
            vessel_id=vessel_id,
            vessel_name=vessel_name,
            vessel_repo_url=vessel_repo_url,
            vessel_default_branch=vessel_default_branch,
            fleet_id=fleet_id,
            captain_id=captain_id,
            captain_name=captain_name,
            captain_runtime=captain_runtime,
            captain_model=captain_model,
            model_endpoint_id=model_endpoint_id,
            employee_name=employee_name,
            pipeline_stage=pipeline_stage,
            harbor_id=harbor_id,
            harbor_name=harbor_name,
            dock_id=dock_id,
            merge_entry_id=merge_entry_id,
            incident_id=incident_id,
            stage_outcome_id=stage_outcome_id,
            parent_mission_id=parent_mission_id,
            rescue_of_mission_id=rescue_of_mission_id,
            branch_name=branch_name,
            redispatch_attempts=redispatch_attempts,
            output_repair_attempts=output_repair_attempts,
            no_op_redispatch_attempts=no_op_redispatch_attempts,
            model_timeout_recoveries=model_timeout_recoveries,
            process_exit_recoveries=process_exit_recoveries,
            admiral_restart_recoveries=admiral_restart_recoveries,
            host_lost_recoveries=host_lost_recoveries,
            rescue_chain=rescue_chain,
        )

        black_box_subject.additional_properties = d
        return black_box_subject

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
