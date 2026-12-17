from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.approval_timeout_decision_enum import ApprovalTimeoutDecisionEnum
from ..wire import camel_names

T = TypeVar("T", bound="RunApprovalOptions")

_WIRE_NAMES = camel_names(
    "ApproveAll",
    "TimeoutSeconds",
    "TimeoutDecision",
)


@_attrs_define
class RunApprovalOptions:
    """
    Attributes:
        approve_all (bool):
        timeout_seconds (int):
        timeout_decision (ApprovalTimeoutDecisionEnum):
    """

    approve_all: bool
    timeout_seconds: int
    timeout_decision: ApprovalTimeoutDecisionEnum
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        approve_all = self.approve_all

        timeout_seconds = self.timeout_seconds

        timeout_decision = self.timeout_decision.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ApproveAll": approve_all,
                "TimeoutSeconds": timeout_seconds,
                "TimeoutDecision": timeout_decision,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        approve_all = d.pop("ApproveAll")

        timeout_seconds = d.pop("TimeoutSeconds")

        timeout_decision = ApprovalTimeoutDecisionEnum(d.pop("TimeoutDecision"))

        run_approval_options = cls(
            approve_all=approve_all,
            timeout_seconds=timeout_seconds,
            timeout_decision=timeout_decision,
        )

        run_approval_options.additional_properties = d
        return run_approval_options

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
