from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.runtime_failure_kind_enum import RuntimeFailureKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxMechanism")

_WIRE_NAMES = camel_names(
    "StackFrames",
    "ExceptionType",
    "ExceptionMessage",
    "ExitCode",
    "RuntimeFailureKind",
    "FailingCommand",
    "CommandExitCode",
    "CommandOutputTail",
    "GitOperation",
    "GitStderrTail",
)


@_attrs_define
class BlackBoxMechanism:
    """
    Attributes:
        stack_frames (list[str]):
        exception_type (None | str | Unset):
        exception_message (None | str | Unset):
        exit_code (int | None | Unset):
        runtime_failure_kind (None | RuntimeFailureKindEnum | Unset):
        failing_command (None | str | Unset):
        command_exit_code (int | None | Unset):
        command_output_tail (None | str | Unset):
        git_operation (None | str | Unset):
        git_stderr_tail (None | str | Unset):
    """

    stack_frames: list[str]
    exception_type: None | str | Unset = UNSET
    exception_message: None | str | Unset = UNSET
    exit_code: int | None | Unset = UNSET
    runtime_failure_kind: None | RuntimeFailureKindEnum | Unset = UNSET
    failing_command: None | str | Unset = UNSET
    command_exit_code: int | None | Unset = UNSET
    command_output_tail: None | str | Unset = UNSET
    git_operation: None | str | Unset = UNSET
    git_stderr_tail: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        stack_frames = self.stack_frames

        exception_type: None | str | Unset
        if isinstance(self.exception_type, Unset):
            exception_type = UNSET
        else:
            exception_type = self.exception_type

        exception_message: None | str | Unset
        if isinstance(self.exception_message, Unset):
            exception_message = UNSET
        else:
            exception_message = self.exception_message

        exit_code: int | None | Unset
        if isinstance(self.exit_code, Unset):
            exit_code = UNSET
        else:
            exit_code = self.exit_code

        runtime_failure_kind: None | str | Unset
        if isinstance(self.runtime_failure_kind, Unset):
            runtime_failure_kind = UNSET
        elif isinstance(self.runtime_failure_kind, RuntimeFailureKindEnum):
            runtime_failure_kind = self.runtime_failure_kind.value
        else:
            runtime_failure_kind = self.runtime_failure_kind

        failing_command: None | str | Unset
        if isinstance(self.failing_command, Unset):
            failing_command = UNSET
        else:
            failing_command = self.failing_command

        command_exit_code: int | None | Unset
        if isinstance(self.command_exit_code, Unset):
            command_exit_code = UNSET
        else:
            command_exit_code = self.command_exit_code

        command_output_tail: None | str | Unset
        if isinstance(self.command_output_tail, Unset):
            command_output_tail = UNSET
        else:
            command_output_tail = self.command_output_tail

        git_operation: None | str | Unset
        if isinstance(self.git_operation, Unset):
            git_operation = UNSET
        else:
            git_operation = self.git_operation

        git_stderr_tail: None | str | Unset
        if isinstance(self.git_stderr_tail, Unset):
            git_stderr_tail = UNSET
        else:
            git_stderr_tail = self.git_stderr_tail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "StackFrames": stack_frames,
            }
        )
        if exception_type is not UNSET:
            field_dict["ExceptionType"] = exception_type
        if exception_message is not UNSET:
            field_dict["ExceptionMessage"] = exception_message
        if exit_code is not UNSET:
            field_dict["ExitCode"] = exit_code
        if runtime_failure_kind is not UNSET:
            field_dict["RuntimeFailureKind"] = runtime_failure_kind
        if failing_command is not UNSET:
            field_dict["FailingCommand"] = failing_command
        if command_exit_code is not UNSET:
            field_dict["CommandExitCode"] = command_exit_code
        if command_output_tail is not UNSET:
            field_dict["CommandOutputTail"] = command_output_tail
        if git_operation is not UNSET:
            field_dict["GitOperation"] = git_operation
        if git_stderr_tail is not UNSET:
            field_dict["GitStderrTail"] = git_stderr_tail

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        stack_frames = cast(list[str], d.pop("StackFrames"))

        def _parse_exception_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        exception_type = _parse_exception_type(d.pop("ExceptionType", UNSET))

        def _parse_exception_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        exception_message = _parse_exception_message(d.pop("ExceptionMessage", UNSET))

        def _parse_exit_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        exit_code = _parse_exit_code(d.pop("ExitCode", UNSET))

        def _parse_runtime_failure_kind(data: object) -> None | RuntimeFailureKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                runtime_failure_kind_type_0 = RuntimeFailureKindEnum(data)

                return runtime_failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeFailureKindEnum | Unset, data)

        runtime_failure_kind = _parse_runtime_failure_kind(d.pop("RuntimeFailureKind", UNSET))

        def _parse_failing_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failing_command = _parse_failing_command(d.pop("FailingCommand", UNSET))

        def _parse_command_exit_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        command_exit_code = _parse_command_exit_code(d.pop("CommandExitCode", UNSET))

        def _parse_command_output_tail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command_output_tail = _parse_command_output_tail(d.pop("CommandOutputTail", UNSET))

        def _parse_git_operation(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        git_operation = _parse_git_operation(d.pop("GitOperation", UNSET))

        def _parse_git_stderr_tail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        git_stderr_tail = _parse_git_stderr_tail(d.pop("GitStderrTail", UNSET))

        black_box_mechanism = cls(
            stack_frames=stack_frames,
            exception_type=exception_type,
            exception_message=exception_message,
            exit_code=exit_code,
            runtime_failure_kind=runtime_failure_kind,
            failing_command=failing_command,
            command_exit_code=command_exit_code,
            command_output_tail=command_output_tail,
            git_operation=git_operation,
            git_stderr_tail=git_stderr_tail,
        )

        black_box_mechanism.additional_properties = d
        return black_box_mechanism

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
