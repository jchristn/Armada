from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.workspace_kind_enum import WorkspaceKindEnum
from ..wire import camel_names

T = TypeVar("T", bound="GateWorkspaceResult")

_WIRE_NAMES = camel_names(
    "WorkspaceKind",
    "Attempts",
    "Completed",
    "Failed",
)


@_attrs_define
class GateWorkspaceResult:
    """
    Attributes:
        workspace_kind (WorkspaceKindEnum):
        attempts (int):
        completed (int):
        failed (int):
    """

    workspace_kind: WorkspaceKindEnum
    attempts: int
    completed: int
    failed: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        workspace_kind = self.workspace_kind.value

        attempts = self.attempts

        completed = self.completed

        failed = self.failed

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "WorkspaceKind": workspace_kind,
                "Attempts": attempts,
                "Completed": completed,
                "Failed": failed,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        workspace_kind = WorkspaceKindEnum(d.pop("WorkspaceKind"))

        attempts = d.pop("Attempts")

        completed = d.pop("Completed")

        failed = d.pop("Failed")

        gate_workspace_result = cls(
            workspace_kind=workspace_kind,
            attempts=attempts,
            completed=completed,
            failed=failed,
        )

        gate_workspace_result.additional_properties = d
        return gate_workspace_result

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
