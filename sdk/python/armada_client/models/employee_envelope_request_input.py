from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tier_enum import CaptainTierEnum
from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_target_input import CaptainTargetInput


T = TypeVar("T", bound="EmployeeEnvelopeRequestInput")

_WIRE_NAMES = camel_names(
    "Duty",
    "Tier",
    "CaptainTarget",
    "MaxFiles",
    "MaxSteps",
    "MaxContextTokens",
    "Capabilities",
    "AcceptMeasured",
    "Reason",
)


@_attrs_define
class EmployeeEnvelopeRequestInput:
    """
    Attributes:
        duty (DutyEnum | None | Unset):
        tier (CaptainTierEnum | None | Unset):
        captain_target (CaptainTargetInput | None | Unset):
        max_files (int | None | Unset):
        max_steps (int | None | Unset):
        max_context_tokens (int | None | Unset):
        capabilities (list[str] | None | Unset):
        accept_measured (bool | Unset):
        reason (None | str | Unset):
    """

    duty: DutyEnum | None | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    captain_target: CaptainTargetInput | None | Unset = UNSET
    max_files: int | None | Unset = UNSET
    max_steps: int | None | Unset = UNSET
    max_context_tokens: int | None | Unset = UNSET
    capabilities: list[str] | None | Unset = UNSET
    accept_measured: bool | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        captain_target: dict[str, Any] | None | Unset
        if isinstance(self.captain_target, Unset):
            captain_target = UNSET
        elif isinstance(self.captain_target, CaptainTargetInput):
            captain_target = self.captain_target.to_dict()
        else:
            captain_target = self.captain_target

        max_files: int | None | Unset
        if isinstance(self.max_files, Unset):
            max_files = UNSET
        else:
            max_files = self.max_files

        max_steps: int | None | Unset
        if isinstance(self.max_steps, Unset):
            max_steps = UNSET
        else:
            max_steps = self.max_steps

        max_context_tokens: int | None | Unset
        if isinstance(self.max_context_tokens, Unset):
            max_context_tokens = UNSET
        else:
            max_context_tokens = self.max_context_tokens

        capabilities: list[str] | None | Unset
        if isinstance(self.capabilities, Unset):
            capabilities = UNSET
        elif isinstance(self.capabilities, list):
            capabilities = self.capabilities

        else:
            capabilities = self.capabilities

        accept_measured = self.accept_measured

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if captain_target is not UNSET:
            field_dict["CaptainTarget"] = captain_target
        if max_files is not UNSET:
            field_dict["MaxFiles"] = max_files
        if max_steps is not UNSET:
            field_dict["MaxSteps"] = max_steps
        if max_context_tokens is not UNSET:
            field_dict["MaxContextTokens"] = max_context_tokens
        if capabilities is not UNSET:
            field_dict["Capabilities"] = capabilities
        if accept_measured is not UNSET:
            field_dict["AcceptMeasured"] = accept_measured
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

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

        def _parse_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tier_type_0 = CaptainTierEnum(data)

                return tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        tier = _parse_tier(d.pop("Tier", UNSET))

        def _parse_captain_target(data: object) -> CaptainTargetInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_target_type_0 = CaptainTargetInput.from_dict(data)

                return captain_target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetInput | None | Unset, data)

        captain_target = _parse_captain_target(d.pop("CaptainTarget", UNSET))

        def _parse_max_files(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_files = _parse_max_files(d.pop("MaxFiles", UNSET))

        def _parse_max_steps(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_steps = _parse_max_steps(d.pop("MaxSteps", UNSET))

        def _parse_max_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_context_tokens = _parse_max_context_tokens(d.pop("MaxContextTokens", UNSET))

        def _parse_capabilities(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                capabilities_type_0 = cast(list[str], data)

                return capabilities_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        capabilities = _parse_capabilities(d.pop("Capabilities", UNSET))

        accept_measured = d.pop("AcceptMeasured", UNSET)

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        employee_envelope_request_input = cls(
            duty=duty,
            tier=tier,
            captain_target=captain_target,
            max_files=max_files,
            max_steps=max_steps,
            max_context_tokens=max_context_tokens,
            capabilities=capabilities,
            accept_measured=accept_measured,
            reason=reason,
        )

        employee_envelope_request_input.additional_properties = d
        return employee_envelope_request_input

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
