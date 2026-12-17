from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.fleet_action_kind_enum import FleetActionKindEnum
from ..models.mission_mode_enum import MissionModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.fleet_action_input import FleetActionInput


T = TypeVar("T", bound="FleetAction")

_WIRE_NAMES = camel_names(
    "MissionMode",
    "RequiredTools",
    "RequiresNetwork",
    "Inputs",
    "Id",
    "Name",
    "Kind",
    "TimeoutSeconds",
    "DefaultConcurrency",
    "RequiresCleanWorkingTree",
    "IsBuiltIn",
    "Active",
    "CreatedUtc",
    "LastUpdateUtc",
    "CommandWindows",
    "OutputParser",
    "ScanSourceActionKey",
    "ApplicabilityCommand",
    "ApplicabilityCommandWindows",
    "TenantId",
    "UserId",
    "Description",
    "CommandText",
    "PromptTemplate",
    "PipelineId",
    "EmployeeName",
    "EmployeeId",
    "Duty",
    "BuiltInKey",
)


@_attrs_define
class FleetAction:
    """
    Attributes:
        mission_mode (MissionModeEnum):
        required_tools (list[str]):
        requires_network (bool):
        inputs (list[FleetActionInput]):
        id (str):
        name (str):
        kind (FleetActionKindEnum):
        timeout_seconds (int):
        default_concurrency (int):
        requires_clean_working_tree (bool):
        is_built_in (bool):
        active (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        command_windows (None | str | Unset):
        output_parser (None | str | Unset):
        scan_source_action_key (None | str | Unset):
        applicability_command (None | str | Unset):
        applicability_command_windows (None | str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        description (None | str | Unset):
        command_text (None | str | Unset):
        prompt_template (None | str | Unset):
        pipeline_id (None | str | Unset):
        employee_name (None | str | Unset):
        employee_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        built_in_key (None | str | Unset):
    """

    mission_mode: MissionModeEnum
    required_tools: list[str]
    requires_network: bool
    inputs: list[FleetActionInput]
    id: str
    name: str
    kind: FleetActionKindEnum
    timeout_seconds: int
    default_concurrency: int
    requires_clean_working_tree: bool
    is_built_in: bool
    active: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    command_windows: None | str | Unset = UNSET
    output_parser: None | str | Unset = UNSET
    scan_source_action_key: None | str | Unset = UNSET
    applicability_command: None | str | Unset = UNSET
    applicability_command_windows: None | str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    command_text: None | str | Unset = UNSET
    prompt_template: None | str | Unset = UNSET
    pipeline_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    built_in_key: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_mode = self.mission_mode.value

        required_tools = self.required_tools

        requires_network = self.requires_network

        inputs = []
        for inputs_item_data in self.inputs:
            inputs_item = inputs_item_data.to_dict()
            inputs.append(inputs_item)

        id = self.id

        name = self.name

        kind = self.kind.value

        timeout_seconds = self.timeout_seconds

        default_concurrency = self.default_concurrency

        requires_clean_working_tree = self.requires_clean_working_tree

        is_built_in = self.is_built_in

        active = self.active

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

        built_in_key: None | str | Unset
        if isinstance(self.built_in_key, Unset):
            built_in_key = UNSET
        else:
            built_in_key = self.built_in_key

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionMode": mission_mode,
                "RequiredTools": required_tools,
                "RequiresNetwork": requires_network,
                "Inputs": inputs,
                "Id": id,
                "Name": name,
                "Kind": kind,
                "TimeoutSeconds": timeout_seconds,
                "DefaultConcurrency": default_concurrency,
                "RequiresCleanWorkingTree": requires_clean_working_tree,
                "IsBuiltIn": is_built_in,
                "Active": active,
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
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if description is not UNSET:
            field_dict["Description"] = description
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
        if built_in_key is not UNSET:
            field_dict["BuiltInKey"] = built_in_key

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.fleet_action_input import FleetActionInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_mode = MissionModeEnum(d.pop("MissionMode"))

        required_tools = cast(list[str], d.pop("RequiredTools"))

        requires_network = d.pop("RequiresNetwork")

        inputs = []
        _inputs = d.pop("Inputs")
        for inputs_item_data in _inputs:
            inputs_item = FleetActionInput.from_dict(inputs_item_data)

            inputs.append(inputs_item)

        id = d.pop("Id")

        name = d.pop("Name")

        kind = FleetActionKindEnum(d.pop("Kind"))

        timeout_seconds = d.pop("TimeoutSeconds")

        default_concurrency = d.pop("DefaultConcurrency")

        requires_clean_working_tree = d.pop("RequiresCleanWorkingTree")

        is_built_in = d.pop("IsBuiltIn")

        active = d.pop("Active")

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

        def _parse_built_in_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        built_in_key = _parse_built_in_key(d.pop("BuiltInKey", UNSET))

        fleet_action = cls(
            mission_mode=mission_mode,
            required_tools=required_tools,
            requires_network=requires_network,
            inputs=inputs,
            id=id,
            name=name,
            kind=kind,
            timeout_seconds=timeout_seconds,
            default_concurrency=default_concurrency,
            requires_clean_working_tree=requires_clean_working_tree,
            is_built_in=is_built_in,
            active=active,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            command_windows=command_windows,
            output_parser=output_parser,
            scan_source_action_key=scan_source_action_key,
            applicability_command=applicability_command,
            applicability_command_windows=applicability_command_windows,
            tenant_id=tenant_id,
            user_id=user_id,
            description=description,
            command_text=command_text,
            prompt_template=prompt_template,
            pipeline_id=pipeline_id,
            employee_name=employee_name,
            employee_id=employee_id,
            duty=duty,
            built_in_key=built_in_key,
        )

        fleet_action.additional_properties = d
        return fleet_action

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
