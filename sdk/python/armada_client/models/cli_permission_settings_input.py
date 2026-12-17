from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.approval_timeout_decision_enum import ApprovalTimeoutDecisionEnum
from ..models.cli_permission_policy_enum import CliPermissionPolicyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CliPermissionSettingsInput")

_WIRE_NAMES = camel_names(
    "TimeoutDecision",
    "AskDefaultPolicy",
    "MissionDefaultPolicy",
    "AllowOwnerApproval",
    "PromptTimeoutSeconds",
)


@_attrs_define
class CliPermissionSettingsInput:
    """
    Attributes:
        timeout_decision (ApprovalTimeoutDecisionEnum | Unset):
        ask_default_policy (CliPermissionPolicyEnum | Unset):
        mission_default_policy (CliPermissionPolicyEnum | Unset):
        allow_owner_approval (bool | Unset):
        prompt_timeout_seconds (int | Unset):
    """

    timeout_decision: ApprovalTimeoutDecisionEnum | Unset = UNSET
    ask_default_policy: CliPermissionPolicyEnum | Unset = UNSET
    mission_default_policy: CliPermissionPolicyEnum | Unset = UNSET
    allow_owner_approval: bool | Unset = UNSET
    prompt_timeout_seconds: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        timeout_decision: str | Unset = UNSET
        if not isinstance(self.timeout_decision, Unset):
            timeout_decision = self.timeout_decision.value

        ask_default_policy: str | Unset = UNSET
        if not isinstance(self.ask_default_policy, Unset):
            ask_default_policy = self.ask_default_policy.value

        mission_default_policy: str | Unset = UNSET
        if not isinstance(self.mission_default_policy, Unset):
            mission_default_policy = self.mission_default_policy.value

        allow_owner_approval = self.allow_owner_approval

        prompt_timeout_seconds = self.prompt_timeout_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if timeout_decision is not UNSET:
            field_dict["TimeoutDecision"] = timeout_decision
        if ask_default_policy is not UNSET:
            field_dict["AskDefaultPolicy"] = ask_default_policy
        if mission_default_policy is not UNSET:
            field_dict["MissionDefaultPolicy"] = mission_default_policy
        if allow_owner_approval is not UNSET:
            field_dict["AllowOwnerApproval"] = allow_owner_approval
        if prompt_timeout_seconds is not UNSET:
            field_dict["PromptTimeoutSeconds"] = prompt_timeout_seconds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _timeout_decision = d.pop("TimeoutDecision", UNSET)
        timeout_decision: ApprovalTimeoutDecisionEnum | Unset
        if isinstance(_timeout_decision, Unset):
            timeout_decision = UNSET
        else:
            timeout_decision = ApprovalTimeoutDecisionEnum(_timeout_decision)

        _ask_default_policy = d.pop("AskDefaultPolicy", UNSET)
        ask_default_policy: CliPermissionPolicyEnum | Unset
        if isinstance(_ask_default_policy, Unset):
            ask_default_policy = UNSET
        else:
            ask_default_policy = CliPermissionPolicyEnum(_ask_default_policy)

        _mission_default_policy = d.pop("MissionDefaultPolicy", UNSET)
        mission_default_policy: CliPermissionPolicyEnum | Unset
        if isinstance(_mission_default_policy, Unset):
            mission_default_policy = UNSET
        else:
            mission_default_policy = CliPermissionPolicyEnum(_mission_default_policy)

        allow_owner_approval = d.pop("AllowOwnerApproval", UNSET)

        prompt_timeout_seconds = d.pop("PromptTimeoutSeconds", UNSET)

        cli_permission_settings_input = cls(
            timeout_decision=timeout_decision,
            ask_default_policy=ask_default_policy,
            mission_default_policy=mission_default_policy,
            allow_owner_approval=allow_owner_approval,
            prompt_timeout_seconds=prompt_timeout_seconds,
        )

        cli_permission_settings_input.additional_properties = d
        return cli_permission_settings_input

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
