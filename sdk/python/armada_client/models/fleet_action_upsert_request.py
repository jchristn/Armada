from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.fleet_action_kind_enum import FleetActionKindEnum
from ..models.mission_mode_enum import MissionModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.fleet_action_input_input import FleetActionInputInput


T = TypeVar("T", bound="FleetActionUpsertRequest")

_WIRE_NAMES = camel_names(
    "CommandWindows",
    "OutputParser",
    "ScanSourceActionKey",
    "ApplicabilityCommand",
    "ApplicabilityCommandWindows",
    "MissionMode",
    "RequiredTools",
    "RequiresNetwork",
    "Inputs",
    "Name",
    "Description",
    "Kind",
    "CommandText",
    "PromptTemplate",
    "PipelineId",
    "Employee",
    "Duty",
    "TimeoutSeconds",
    "DefaultConcurrency",
    "RequiresCleanWorkingTree",
)


@_attrs_define
class FleetActionUpsertRequest:
    """
    Attributes:
        command_windows (None | str | Unset):
        output_parser (None | str | Unset):
        scan_source_action_key (None | str | Unset):
        applicability_command (None | str | Unset):
        applicability_command_windows (None | str | Unset):
        mission_mode (MissionModeEnum | None | Unset):
        required_tools (list[str] | None | Unset):
        requires_network (bool | None | Unset):
        inputs (list[FleetActionInputInput] | None | Unset):
        name (None | str | Unset):
        description (None | str | Unset):
        kind (FleetActionKindEnum | None | Unset):
        command_text (None | str | Unset):
        prompt_template (None | str | Unset):
        pipeline_id (None | str | Unset):
        employee (None | str | Unset):
        duty (DutyEnum | None | Unset):
        timeout_seconds (int | None | Unset):
        default_concurrency (int | None | Unset):
        requires_clean_working_tree (bool | None | Unset):
    """

    command_windows: None | str | Unset = UNSET
    output_parser: None | str | Unset = UNSET
    scan_source_action_key: None | str | Unset = UNSET
    applicability_command: None | str | Unset = UNSET
    applicability_command_windows: None | str | Unset = UNSET
    mission_mode: MissionModeEnum | None | Unset = UNSET
    required_tools: list[str] | None | Unset = UNSET
    requires_network: bool | None | Unset = UNSET
    inputs: list[FleetActionInputInput] | None | Unset = UNSET
    name: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    kind: FleetActionKindEnum | None | Unset = UNSET
    command_text: None | str | Unset = UNSET
    prompt_template: None | str | Unset = UNSET
    pipeline_id: None | str | Unset = UNSET
    employee: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    timeout_seconds: int | None | Unset = UNSET
    default_concurrency: int | None | Unset = UNSET
    requires_clean_working_tree: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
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

        mission_mode: None | str | Unset
        if isinstance(self.mission_mode, Unset):
            mission_mode = UNSET
        elif isinstance(self.mission_mode, MissionModeEnum):
            mission_mode = self.mission_mode.value
        else:
            mission_mode = self.mission_mode

        required_tools: list[str] | None | Unset
        if isinstance(self.required_tools, Unset):
            required_tools = UNSET
        elif isinstance(self.required_tools, list):
            required_tools = self.required_tools

        else:
            required_tools = self.required_tools

        requires_network: bool | None | Unset
        if isinstance(self.requires_network, Unset):
            requires_network = UNSET
        else:
            requires_network = self.requires_network

        inputs: list[dict[str, Any]] | None | Unset
        if isinstance(self.inputs, Unset):
            inputs = UNSET
        elif isinstance(self.inputs, list):
            inputs = []
            for inputs_type_0_item_data in self.inputs:
                inputs_type_0_item = inputs_type_0_item_data.to_dict()
                inputs.append(inputs_type_0_item)

        else:
            inputs = self.inputs

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, FleetActionKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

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

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        timeout_seconds: int | None | Unset
        if isinstance(self.timeout_seconds, Unset):
            timeout_seconds = UNSET
        else:
            timeout_seconds = self.timeout_seconds

        default_concurrency: int | None | Unset
        if isinstance(self.default_concurrency, Unset):
            default_concurrency = UNSET
        else:
            default_concurrency = self.default_concurrency

        requires_clean_working_tree: bool | None | Unset
        if isinstance(self.requires_clean_working_tree, Unset):
            requires_clean_working_tree = UNSET
        else:
            requires_clean_working_tree = self.requires_clean_working_tree

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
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
        if mission_mode is not UNSET:
            field_dict["MissionMode"] = mission_mode
        if required_tools is not UNSET:
            field_dict["RequiredTools"] = required_tools
        if requires_network is not UNSET:
            field_dict["RequiresNetwork"] = requires_network
        if inputs is not UNSET:
            field_dict["Inputs"] = inputs
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if command_text is not UNSET:
            field_dict["CommandText"] = command_text
        if prompt_template is not UNSET:
            field_dict["PromptTemplate"] = prompt_template
        if pipeline_id is not UNSET:
            field_dict["PipelineId"] = pipeline_id
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if timeout_seconds is not UNSET:
            field_dict["TimeoutSeconds"] = timeout_seconds
        if default_concurrency is not UNSET:
            field_dict["DefaultConcurrency"] = default_concurrency
        if requires_clean_working_tree is not UNSET:
            field_dict["RequiresCleanWorkingTree"] = requires_clean_working_tree

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.fleet_action_input_input import FleetActionInputInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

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

        def _parse_mission_mode(data: object) -> MissionModeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                mission_mode_type_0 = MissionModeEnum(data)

                return mission_mode_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionModeEnum | None | Unset, data)

        mission_mode = _parse_mission_mode(d.pop("MissionMode", UNSET))

        def _parse_required_tools(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                required_tools_type_0 = cast(list[str], data)

                return required_tools_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        required_tools = _parse_required_tools(d.pop("RequiredTools", UNSET))

        def _parse_requires_network(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        requires_network = _parse_requires_network(d.pop("RequiresNetwork", UNSET))

        def _parse_inputs(data: object) -> list[FleetActionInputInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                inputs_type_0 = []
                _inputs_type_0 = data
                for inputs_type_0_item_data in _inputs_type_0:
                    inputs_type_0_item = FleetActionInputInput.from_dict(inputs_type_0_item_data)

                    inputs_type_0.append(inputs_type_0_item)

                return inputs_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[FleetActionInputInput] | None | Unset, data)

        inputs = _parse_inputs(d.pop("Inputs", UNSET))

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_kind(data: object) -> FleetActionKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = FleetActionKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FleetActionKindEnum | None | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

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

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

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

        def _parse_timeout_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        timeout_seconds = _parse_timeout_seconds(d.pop("TimeoutSeconds", UNSET))

        def _parse_default_concurrency(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        default_concurrency = _parse_default_concurrency(d.pop("DefaultConcurrency", UNSET))

        def _parse_requires_clean_working_tree(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        requires_clean_working_tree = _parse_requires_clean_working_tree(d.pop("RequiresCleanWorkingTree", UNSET))

        fleet_action_upsert_request = cls(
            command_windows=command_windows,
            output_parser=output_parser,
            scan_source_action_key=scan_source_action_key,
            applicability_command=applicability_command,
            applicability_command_windows=applicability_command_windows,
            mission_mode=mission_mode,
            required_tools=required_tools,
            requires_network=requires_network,
            inputs=inputs,
            name=name,
            description=description,
            kind=kind,
            command_text=command_text,
            prompt_template=prompt_template,
            pipeline_id=pipeline_id,
            employee=employee,
            duty=duty,
            timeout_seconds=timeout_seconds,
            default_concurrency=default_concurrency,
            requires_clean_working_tree=requires_clean_working_tree,
        )

        fleet_action_upsert_request.additional_properties = d
        return fleet_action_upsert_request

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
