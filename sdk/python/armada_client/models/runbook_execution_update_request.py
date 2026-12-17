from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.runbook_execution_status_enum import RunbookExecutionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.runbook_execution_update_request_step_notes_type_0 import RunbookExecutionUpdateRequestStepNotesType0


T = TypeVar("T", bound="RunbookExecutionUpdateRequest")

_WIRE_NAMES = camel_names(
    "Status",
    "CompletedStepIds",
    "StepNotes",
    "Notes",
)


@_attrs_define
class RunbookExecutionUpdateRequest:
    """
    Attributes:
        status (None | RunbookExecutionStatusEnum | Unset):
        completed_step_ids (list[str] | None | Unset):
        step_notes (None | RunbookExecutionUpdateRequestStepNotesType0 | Unset):
        notes (None | str | Unset):
    """

    status: None | RunbookExecutionStatusEnum | Unset = UNSET
    completed_step_ids: list[str] | None | Unset = UNSET
    step_notes: None | RunbookExecutionUpdateRequestStepNotesType0 | Unset = UNSET
    notes: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.runbook_execution_update_request_step_notes_type_0 import (
            RunbookExecutionUpdateRequestStepNotesType0,  # noqa: PLC0415
        )

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, RunbookExecutionStatusEnum):
            status = self.status.value
        else:
            status = self.status

        completed_step_ids: list[str] | None | Unset
        if isinstance(self.completed_step_ids, Unset):
            completed_step_ids = UNSET
        elif isinstance(self.completed_step_ids, list):
            completed_step_ids = self.completed_step_ids

        else:
            completed_step_ids = self.completed_step_ids

        step_notes: dict[str, Any] | None | Unset
        if isinstance(self.step_notes, Unset):
            step_notes = UNSET
        elif isinstance(self.step_notes, RunbookExecutionUpdateRequestStepNotesType0):
            step_notes = self.step_notes.to_dict()
        else:
            step_notes = self.step_notes

        notes: None | str | Unset
        if isinstance(self.notes, Unset):
            notes = UNSET
        else:
            notes = self.notes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if status is not UNSET:
            field_dict["Status"] = status
        if completed_step_ids is not UNSET:
            field_dict["CompletedStepIds"] = completed_step_ids
        if step_notes is not UNSET:
            field_dict["StepNotes"] = step_notes
        if notes is not UNSET:
            field_dict["Notes"] = notes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runbook_execution_update_request_step_notes_type_0 import (
            RunbookExecutionUpdateRequestStepNotesType0,  # noqa: PLC0415
        )

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_status(data: object) -> None | RunbookExecutionStatusEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                status_type_0 = RunbookExecutionStatusEnum(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RunbookExecutionStatusEnum | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_completed_step_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                completed_step_ids_type_0 = cast(list[str], data)

                return completed_step_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        completed_step_ids = _parse_completed_step_ids(d.pop("CompletedStepIds", UNSET))

        def _parse_step_notes(data: object) -> None | RunbookExecutionUpdateRequestStepNotesType0 | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                step_notes_type_0 = RunbookExecutionUpdateRequestStepNotesType0.from_dict(data)

                return step_notes_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RunbookExecutionUpdateRequestStepNotesType0 | Unset, data)

        step_notes = _parse_step_notes(d.pop("StepNotes", UNSET))

        def _parse_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        notes = _parse_notes(d.pop("Notes", UNSET))

        runbook_execution_update_request = cls(
            status=status,
            completed_step_ids=completed_step_ids,
            step_notes=step_notes,
            notes=notes,
        )

        runbook_execution_update_request.additional_properties = d
        return runbook_execution_update_request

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
