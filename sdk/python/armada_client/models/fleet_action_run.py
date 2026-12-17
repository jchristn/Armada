from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.fleet_action_kind_enum import FleetActionKindEnum
from ..models.fleet_action_run_status_enum import FleetActionRunStatusEnum
from ..models.mission_mode_enum import MissionModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.fleet_action_input import FleetActionInput
    from ..models.fleet_action_run_input_values import FleetActionRunInputValues
    from ..models.run_approval_options import RunApprovalOptions


T = TypeVar("T", bound="FleetActionRun")

_WIRE_NAMES = camel_names(
    "MissionMode",
    "RequiredTools",
    "RequiresNetwork",
    "Inputs",
    "InputValues",
    "FindingsCount",
    "Id",
    "ActionName",
    "Kind",
    "TimeoutSeconds",
    "RequiresCleanWorkingTree",
    "Concurrency",
    "Status",
    "TargetCount",
    "SucceededCount",
    "FailedCount",
    "SkippedCount",
    "CancelledCount",
    "CreatedUtc",
    "LastUpdateUtc",
    "CommandWindows",
    "OutputParser",
    "ScanSourceActionKey",
    "ApplicabilityCommand",
    "ApplicabilityCommandWindows",
    "ApprovalOptions",
    "TenantId",
    "UserId",
    "ActionId",
    "CommandText",
    "PromptTemplate",
    "PipelineId",
    "EmployeeName",
    "EmployeeId",
    "Duty",
    "StartedUtc",
    "CompletedUtc",
)


@_attrs_define
class FleetActionRun:
    """
    Attributes:
        mission_mode (MissionModeEnum):
        required_tools (list[str]):
        requires_network (bool):
        inputs (list[FleetActionInput]):
        input_values (FleetActionRunInputValues):
        findings_count (int):
        id (str):
        action_name (str):
        kind (FleetActionKindEnum):
        timeout_seconds (int):
        requires_clean_working_tree (bool):
        concurrency (int):
        status (FleetActionRunStatusEnum):
        target_count (int):
        succeeded_count (int):
        failed_count (int):
        skipped_count (int):
        cancelled_count (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        command_windows (None | str | Unset):
        output_parser (None | str | Unset):
        scan_source_action_key (None | str | Unset):
        applicability_command (None | str | Unset):
        applicability_command_windows (None | str | Unset):
        approval_options (None | RunApprovalOptions | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        action_id (None | str | Unset):
        command_text (None | str | Unset):
        prompt_template (None | str | Unset):
        pipeline_id (None | str | Unset):
        employee_name (None | str | Unset):
        employee_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    mission_mode: MissionModeEnum
    required_tools: list[str]
    requires_network: bool
    inputs: list[FleetActionInput]
    input_values: FleetActionRunInputValues
    findings_count: int
    id: str
    action_name: str
    kind: FleetActionKindEnum
    timeout_seconds: int
    requires_clean_working_tree: bool
    concurrency: int
    status: FleetActionRunStatusEnum
    target_count: int
    succeeded_count: int
    failed_count: int
    skipped_count: int
    cancelled_count: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    command_windows: None | str | Unset = UNSET
    output_parser: None | str | Unset = UNSET
    scan_source_action_key: None | str | Unset = UNSET
    applicability_command: None | str | Unset = UNSET
    applicability_command_windows: None | str | Unset = UNSET
    approval_options: None | RunApprovalOptions | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    action_id: None | str | Unset = UNSET
    command_text: None | str | Unset = UNSET
    prompt_template: None | str | Unset = UNSET
    pipeline_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.run_approval_options import RunApprovalOptions  # noqa: PLC0415

        mission_mode = self.mission_mode.value

        required_tools = self.required_tools

        requires_network = self.requires_network

        inputs = []
        for inputs_item_data in self.inputs:
            inputs_item = inputs_item_data.to_dict()
            inputs.append(inputs_item)

        input_values = self.input_values.to_dict()

        findings_count = self.findings_count

        id = self.id

        action_name = self.action_name

        kind = self.kind.value

        timeout_seconds = self.timeout_seconds

        requires_clean_working_tree = self.requires_clean_working_tree

        concurrency = self.concurrency

        status = self.status.value

        target_count = self.target_count

        succeeded_count = self.succeeded_count

        failed_count = self.failed_count

        skipped_count = self.skipped_count

        cancelled_count = self.cancelled_count

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        command_windows: None | str | Unset
        if isinstance(self.command_windows, Unset):
            command_windows = UNSET
        else:
            command_windows = self.command_windows

        output_parser: None | str | Unset
        if isinstance(self.output_parser, Unset):
            output_parser = UNSET
        else:
            output_parser = self.output_parser

        scan_source_action_key: None | str | Unset
        if isinstance(self.scan_source_action_key, Unset):
            scan_source_action_key = UNSET
        else:
            scan_source_action_key = self.scan_source_action_key

        applicability_command: None | str | Unset
        if isinstance(self.applicability_command, Unset):
            applicability_command = UNSET
        else:
            applicability_command = self.applicability_command

        applicability_command_windows: None | str | Unset
        if isinstance(self.applicability_command_windows, Unset):
            applicability_command_windows = UNSET
        else:
            applicability_command_windows = self.applicability_command_windows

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

        action_id: None | str | Unset
        if isinstance(self.action_id, Unset):
            action_id = UNSET
        else:
            action_id = self.action_id

        command_text: None | str | Unset
        if isinstance(self.command_text, Unset):
            command_text = UNSET
        else:
            command_text = self.command_text

        prompt_template: None | str | Unset
        if isinstance(self.prompt_template, Unset):
            prompt_template = UNSET
        else:
            prompt_template = self.prompt_template

        pipeline_id: None | str | Unset
        if isinstance(self.pipeline_id, Unset):
            pipeline_id = UNSET
        else:
            pipeline_id = self.pipeline_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionMode": mission_mode,
                "RequiredTools": required_tools,
                "RequiresNetwork": requires_network,
                "Inputs": inputs,
                "InputValues": input_values,
                "FindingsCount": findings_count,
                "Id": id,
                "ActionName": action_name,
                "Kind": kind,
                "TimeoutSeconds": timeout_seconds,
                "RequiresCleanWorkingTree": requires_clean_working_tree,
                "Concurrency": concurrency,
                "Status": status,
                "TargetCount": target_count,
                "SucceededCount": succeeded_count,
                "FailedCount": failed_count,
                "SkippedCount": skipped_count,
                "CancelledCount": cancelled_count,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if command_windows is not UNSET:
            field_dict["CommandWindows"] = command_windows
        if output_parser is not UNSET:
            field_dict["OutputParser"] = output_parser
        if scan_source_action_key is not UNSET:
            field_dict["ScanSourceActionKey"] = scan_source_action_key
        if applicability_command is not UNSET:
            field_dict["ApplicabilityCommand"] = applicability_command
        if applicability_command_windows is not UNSET:
            field_dict["ApplicabilityCommandWindows"] = applicability_command_windows
        if approval_options is not UNSET:
            field_dict["ApprovalOptions"] = approval_options
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if action_id is not UNSET:
            field_dict["ActionId"] = action_id
        if command_text is not UNSET:
            field_dict["CommandText"] = command_text
        if prompt_template is not UNSET:
            field_dict["PromptTemplate"] = prompt_template
        if pipeline_id is not UNSET:
            field_dict["PipelineId"] = pipeline_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.fleet_action_input import FleetActionInput  # noqa: PLC0415
        from ..models.fleet_action_run_input_values import FleetActionRunInputValues  # noqa: PLC0415
        from ..models.run_approval_options import RunApprovalOptions  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_mode = MissionModeEnum(d.pop("MissionMode"))

        required_tools = cast(list[str], d.pop("RequiredTools"))

        requires_network = d.pop("RequiresNetwork")

        inputs = []
        _inputs = d.pop("Inputs")
        for inputs_item_data in _inputs:
            inputs_item = FleetActionInput.from_dict(inputs_item_data)

            inputs.append(inputs_item)

        input_values = FleetActionRunInputValues.from_dict(d.pop("InputValues"))

        findings_count = d.pop("FindingsCount")

        id = d.pop("Id")

        action_name = d.pop("ActionName")

        kind = FleetActionKindEnum(d.pop("Kind"))

        timeout_seconds = d.pop("TimeoutSeconds")

        requires_clean_working_tree = d.pop("RequiresCleanWorkingTree")

        concurrency = d.pop("Concurrency")

        status = FleetActionRunStatusEnum(d.pop("Status"))

        target_count = d.pop("TargetCount")

        succeeded_count = d.pop("SucceededCount")

        failed_count = d.pop("FailedCount")

        skipped_count = d.pop("SkippedCount")

        cancelled_count = d.pop("CancelledCount")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_command_windows(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command_windows = _parse_command_windows(d.pop("CommandWindows", UNSET))

        def _parse_output_parser(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        output_parser = _parse_output_parser(d.pop("OutputParser", UNSET))

        def _parse_scan_source_action_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scan_source_action_key = _parse_scan_source_action_key(d.pop("ScanSourceActionKey", UNSET))

        def _parse_applicability_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        applicability_command = _parse_applicability_command(d.pop("ApplicabilityCommand", UNSET))

        def _parse_applicability_command_windows(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        applicability_command_windows = _parse_applicability_command_windows(
            d.pop("ApplicabilityCommandWindows", UNSET)
        )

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

        def _parse_action_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        action_id = _parse_action_id(d.pop("ActionId", UNSET))

        def _parse_command_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command_text = _parse_command_text(d.pop("CommandText", UNSET))

        def _parse_prompt_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_template = _parse_prompt_template(d.pop("PromptTemplate", UNSET))

        def _parse_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_id = _parse_pipeline_id(d.pop("PipelineId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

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

        fleet_action_run = cls(
            mission_mode=mission_mode,
            required_tools=required_tools,
            requires_network=requires_network,
            inputs=inputs,
            input_values=input_values,
            findings_count=findings_count,
            id=id,
            action_name=action_name,
            kind=kind,
            timeout_seconds=timeout_seconds,
            requires_clean_working_tree=requires_clean_working_tree,
            concurrency=concurrency,
            status=status,
            target_count=target_count,
            succeeded_count=succeeded_count,
            failed_count=failed_count,
            skipped_count=skipped_count,
            cancelled_count=cancelled_count,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            command_windows=command_windows,
            output_parser=output_parser,
            scan_source_action_key=scan_source_action_key,
            applicability_command=applicability_command,
            applicability_command_windows=applicability_command_windows,
            approval_options=approval_options,
            tenant_id=tenant_id,
            user_id=user_id,
            action_id=action_id,
            command_text=command_text,
            prompt_template=prompt_template,
            pipeline_id=pipeline_id,
            employee_name=employee_name,
            employee_id=employee_id,
            duty=duty,
            started_utc=started_utc,
            completed_utc=completed_utc,
        )

        fleet_action_run.additional_properties = d
        return fleet_action_run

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
