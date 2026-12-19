from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.workspace_kind_enum import WorkspaceKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GateWorkspaceResultInput")

_WIRE_NAMES = camel_names(
    "WorkspaceKind",
    "Attempts",
    "Completed",
    "Failed",
)


@_attrs_define
class GateWorkspaceResultInput:
    """
    Attributes:
        workspace_kind (WorkspaceKindEnum | Unset):
        attempts (int | Unset):
        completed (int | Unset):
        failed (int | Unset):
    """

    workspace_kind: WorkspaceKindEnum | Unset = UNSET
    attempts: int | Unset = UNSET
    completed: int | Unset = UNSET
    failed: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        workspace_kind: str | Unset = UNSET
        if not isinstance(self.workspace_kind, Unset):
            workspace_kind = self.workspace_kind.value

        attempts = self.attempts

        completed = self.completed

        failed = self.failed

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if workspace_kind is not UNSET:
            field_dict["WorkspaceKind"] = workspace_kind
        if attempts is not UNSET:
            field_dict["Attempts"] = attempts
        if completed is not UNSET:
            field_dict["Completed"] = completed
        if failed is not UNSET:
            field_dict["Failed"] = failed

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _workspace_kind = d.pop("WorkspaceKind", UNSET)
        workspace_kind: WorkspaceKindEnum | Unset
        if isinstance(_workspace_kind, Unset):
            workspace_kind = UNSET
        else:
            workspace_kind = WorkspaceKindEnum(_workspace_kind)

        attempts = d.pop("Attempts", UNSET)

        completed = d.pop("Completed", UNSET)

        failed = d.pop("Failed", UNSET)

        gate_workspace_result_input = cls(
            workspace_kind=workspace_kind,
            attempts=attempts,
            completed=completed,
            failed=failed,
        )

        gate_workspace_result_input.additional_properties = d
        return gate_workspace_result_input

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
