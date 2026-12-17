from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.stage_check_reason_enum import StageCheckReasonEnum
from ..models.stage_check_status_enum import StageCheckStatusEnum
from ..models.unit_test_scope_enum import UnitTestScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="StageCheckResult")

_WIRE_NAMES = camel_names(
    "Status",
    "Reason",
    "Commands",
    "PreExistingFailures",
    "DurationMs",
    "CheckedUtc",
    "IsBlocking",
    "UnitTestScope",
    "FailedCommand",
    "ExitCode",
    "FailureMessage",
)


@_attrs_define
class StageCheckResult:
    """
    Attributes:
        status (StageCheckStatusEnum):
        reason (StageCheckReasonEnum):
        commands (list[str]):
        pre_existing_failures (list[str]):
        duration_ms (int):
        checked_utc (datetime.datetime):
        is_blocking (bool):
        unit_test_scope (None | UnitTestScopeEnum | Unset):
        failed_command (None | str | Unset):
        exit_code (int | None | Unset):
        failure_message (None | str | Unset):
    """

    status: StageCheckStatusEnum
    reason: StageCheckReasonEnum
    commands: list[str]
    pre_existing_failures: list[str]
    duration_ms: int
    checked_utc: datetime.datetime
    is_blocking: bool
    unit_test_scope: None | UnitTestScopeEnum | Unset = UNSET
    failed_command: None | str | Unset = UNSET
    exit_code: int | None | Unset = UNSET
    failure_message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status.value

        reason = self.reason.value

        commands = self.commands

        pre_existing_failures = self.pre_existing_failures

        duration_ms = self.duration_ms

        checked_utc = utc_text(self.checked_utc)

        is_blocking = self.is_blocking

        unit_test_scope: None | str | Unset
        if isinstance(self.unit_test_scope, Unset):
            unit_test_scope = UNSET
        elif isinstance(self.unit_test_scope, UnitTestScopeEnum):
            unit_test_scope = self.unit_test_scope.value
        else:
            unit_test_scope = self.unit_test_scope

        failed_command: None | str | Unset
        if isinstance(self.failed_command, Unset):
            failed_command = UNSET
        else:
            failed_command = self.failed_command

        exit_code: int | None | Unset
        if isinstance(self.exit_code, Unset):
            exit_code = UNSET
        else:
            exit_code = self.exit_code

        failure_message: None | str | Unset
        if isinstance(self.failure_message, Unset):
            failure_message = UNSET
        else:
            failure_message = self.failure_message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "Reason": reason,
                "Commands": commands,
                "PreExistingFailures": pre_existing_failures,
                "DurationMs": duration_ms,
                "CheckedUtc": checked_utc,
                "IsBlocking": is_blocking,
            }
        )
        if unit_test_scope is not UNSET:
            field_dict["UnitTestScope"] = unit_test_scope
        if failed_command is not UNSET:
            field_dict["FailedCommand"] = failed_command
        if exit_code is not UNSET:
            field_dict["ExitCode"] = exit_code
        if failure_message is not UNSET:
            field_dict["FailureMessage"] = failure_message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = StageCheckStatusEnum(d.pop("Status"))

        reason = StageCheckReasonEnum(d.pop("Reason"))

        commands = cast(list[str], d.pop("Commands"))

        pre_existing_failures = cast(list[str], d.pop("PreExistingFailures"))

        duration_ms = d.pop("DurationMs")

        checked_utc = datetime.datetime.fromisoformat(d.pop("CheckedUtc"))

        is_blocking = d.pop("IsBlocking")

        def _parse_unit_test_scope(data: object) -> None | UnitTestScopeEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                unit_test_scope_type_0 = UnitTestScopeEnum(data)

                return unit_test_scope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | UnitTestScopeEnum | Unset, data)

        unit_test_scope = _parse_unit_test_scope(d.pop("UnitTestScope", UNSET))

        def _parse_failed_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failed_command = _parse_failed_command(d.pop("FailedCommand", UNSET))

        def _parse_exit_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        exit_code = _parse_exit_code(d.pop("ExitCode", UNSET))

        def _parse_failure_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_message = _parse_failure_message(d.pop("FailureMessage", UNSET))

        stage_check_result = cls(
            status=status,
            reason=reason,
            commands=commands,
            pre_existing_failures=pre_existing_failures,
            duration_ms=duration_ms,
            checked_utc=checked_utc,
            is_blocking=is_blocking,
            unit_test_scope=unit_test_scope,
            failed_command=failed_command,
            exit_code=exit_code,
            failure_message=failure_message,
        )

        stage_check_result.additional_properties = d
        return stage_check_result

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
