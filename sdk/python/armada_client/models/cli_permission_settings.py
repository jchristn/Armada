from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.approval_timeout_decision_enum import ApprovalTimeoutDecisionEnum
from ..models.cli_permission_policy_enum import CliPermissionPolicyEnum
from ..wire import camel_names

T = TypeVar("T", bound="CliPermissionSettings")

_WIRE_NAMES = camel_names(
    "TimeoutDecision",
    "AskDefaultPolicy",
    "MissionDefaultPolicy",
    "AllowOwnerApproval",
    "PromptTimeoutSeconds",
)


@_attrs_define
class CliPermissionSettings:
    """
    Attributes:
        timeout_decision (ApprovalTimeoutDecisionEnum):
        ask_default_policy (CliPermissionPolicyEnum):
        mission_default_policy (CliPermissionPolicyEnum):
        allow_owner_approval (bool):
        prompt_timeout_seconds (int):
    """

    timeout_decision: ApprovalTimeoutDecisionEnum
    ask_default_policy: CliPermissionPolicyEnum
    mission_default_policy: CliPermissionPolicyEnum
    allow_owner_approval: bool
    prompt_timeout_seconds: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        timeout_decision = self.timeout_decision.value

        ask_default_policy = self.ask_default_policy.value

        mission_default_policy = self.mission_default_policy.value

        allow_owner_approval = self.allow_owner_approval

        prompt_timeout_seconds = self.prompt_timeout_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TimeoutDecision": timeout_decision,
                "AskDefaultPolicy": ask_default_policy,
                "MissionDefaultPolicy": mission_default_policy,
                "AllowOwnerApproval": allow_owner_approval,
                "PromptTimeoutSeconds": prompt_timeout_seconds,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        timeout_decision = ApprovalTimeoutDecisionEnum(d.pop("TimeoutDecision"))

        ask_default_policy = CliPermissionPolicyEnum(d.pop("AskDefaultPolicy"))

        mission_default_policy = CliPermissionPolicyEnum(d.pop("MissionDefaultPolicy"))

        allow_owner_approval = d.pop("AllowOwnerApproval")

        prompt_timeout_seconds = d.pop("PromptTimeoutSeconds")

        cli_permission_settings = cls(
            timeout_decision=timeout_decision,
            ask_default_policy=ask_default_policy,
            mission_default_policy=mission_default_policy,
            allow_owner_approval=allow_owner_approval,
            prompt_timeout_seconds=prompt_timeout_seconds,
        )

        cli_permission_settings.additional_properties = d
        return cli_permission_settings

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
