from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.cli_permission_policy_enum import CliPermissionPolicyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CliPermissionSettingsInput")

_WIRE_NAMES = camel_names(
    "TurnDefaultPolicy",
    "MissionDefaultPolicy",
    "AllowOwnerApproval",
    "PromptParkSeconds",
)


@_attrs_define
class CliPermissionSettingsInput:
    """
    Attributes:
        turn_default_policy (CliPermissionPolicyEnum | Unset):
        mission_default_policy (CliPermissionPolicyEnum | Unset):
        allow_owner_approval (bool | Unset):
        prompt_park_seconds (int | Unset):
    """

    turn_default_policy: CliPermissionPolicyEnum | Unset = UNSET
    mission_default_policy: CliPermissionPolicyEnum | Unset = UNSET
    allow_owner_approval: bool | Unset = UNSET
    prompt_park_seconds: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        turn_default_policy: str | Unset = UNSET
        if not isinstance(self.turn_default_policy, Unset):
            turn_default_policy = self.turn_default_policy.value

        mission_default_policy: str | Unset = UNSET
        if not isinstance(self.mission_default_policy, Unset):
            mission_default_policy = self.mission_default_policy.value

        allow_owner_approval = self.allow_owner_approval

        prompt_park_seconds = self.prompt_park_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if turn_default_policy is not UNSET:
            field_dict["TurnDefaultPolicy"] = turn_default_policy
        if mission_default_policy is not UNSET:
            field_dict["MissionDefaultPolicy"] = mission_default_policy
        if allow_owner_approval is not UNSET:
            field_dict["AllowOwnerApproval"] = allow_owner_approval
        if prompt_park_seconds is not UNSET:
            field_dict["PromptParkSeconds"] = prompt_park_seconds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _turn_default_policy = d.pop("TurnDefaultPolicy", UNSET)
        turn_default_policy: CliPermissionPolicyEnum | Unset
        if isinstance(_turn_default_policy, Unset):
            turn_default_policy = UNSET
        else:
            turn_default_policy = CliPermissionPolicyEnum(_turn_default_policy)

        _mission_default_policy = d.pop("MissionDefaultPolicy", UNSET)
        mission_default_policy: CliPermissionPolicyEnum | Unset
        if isinstance(_mission_default_policy, Unset):
            mission_default_policy = UNSET
        else:
            mission_default_policy = CliPermissionPolicyEnum(_mission_default_policy)

        allow_owner_approval = d.pop("AllowOwnerApproval", UNSET)

        prompt_park_seconds = d.pop("PromptParkSeconds", UNSET)

        cli_permission_settings_input = cls(
            turn_default_policy=turn_default_policy,
            mission_default_policy=mission_default_policy,
            allow_owner_approval=allow_owner_approval,
            prompt_park_seconds=prompt_park_seconds,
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
