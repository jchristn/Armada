from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..models.captain_tier_enum import CaptainTierEnum
from ..models.prompt_variant_enum import PromptVariantEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CaptainAssignmentOverrideInput")

_WIRE_NAMES = camel_names(
    "EmployeeName",
    "EmployeeId",
    "CaptainId",
    "LoginId",
    "Runtime",
    "Model",
    "Strategy",
    "FallbackTier",
    "StrictCaptain",
    "PromptVariant",
)


@_attrs_define
class CaptainAssignmentOverrideInput:
    """
    Attributes:
        employee_name (str | Unset):
        employee_id (None | str | Unset):
        captain_id (None | str | Unset):
        login_id (None | str | Unset):
        runtime (AgentRuntimeEnum | None | Unset):
        model (None | str | Unset):
        strategy (CaptainSelectionStrategyEnum | None | Unset):
        fallback_tier (CaptainTierEnum | None | Unset):
        strict_captain (bool | Unset):
        prompt_variant (None | PromptVariantEnum | Unset):
    """

    employee_name: str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    login_id: None | str | Unset = UNSET
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    model: None | str | Unset = UNSET
    strategy: CaptainSelectionStrategyEnum | None | Unset = UNSET
    fallback_tier: CaptainTierEnum | None | Unset = UNSET
    strict_captain: bool | Unset = UNSET
    prompt_variant: None | PromptVariantEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_name = self.employee_name

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        elif isinstance(self.runtime, AgentRuntimeEnum):
            runtime = self.runtime.value
        else:
            runtime = self.runtime

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        strategy: None | str | Unset
        if isinstance(self.strategy, Unset):
            strategy = UNSET
        elif isinstance(self.strategy, CaptainSelectionStrategyEnum):
            strategy = self.strategy.value
        else:
            strategy = self.strategy

        fallback_tier: None | str | Unset
        if isinstance(self.fallback_tier, Unset):
            fallback_tier = UNSET
        elif isinstance(self.fallback_tier, CaptainTierEnum):
            fallback_tier = self.fallback_tier.value
        else:
            fallback_tier = self.fallback_tier

        strict_captain = self.strict_captain

        prompt_variant: None | str | Unset
        if isinstance(self.prompt_variant, Unset):
            prompt_variant = UNSET
        elif isinstance(self.prompt_variant, PromptVariantEnum):
            prompt_variant = self.prompt_variant.value
        else:
            prompt_variant = self.prompt_variant

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if model is not UNSET:
            field_dict["Model"] = model
        if strategy is not UNSET:
            field_dict["Strategy"] = strategy
        if fallback_tier is not UNSET:
            field_dict["FallbackTier"] = fallback_tier
        if strict_captain is not UNSET:
            field_dict["StrictCaptain"] = strict_captain
        if prompt_variant is not UNSET:
            field_dict["PromptVariant"] = prompt_variant

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_name = d.pop("EmployeeName", UNSET)

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_runtime(data: object) -> AgentRuntimeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                runtime_type_0 = AgentRuntimeEnum(data)

                return runtime_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentRuntimeEnum | None | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_strategy(data: object) -> CaptainSelectionStrategyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                strategy_type_0 = CaptainSelectionStrategyEnum(data)

                return strategy_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainSelectionStrategyEnum | None | Unset, data)

        strategy = _parse_strategy(d.pop("Strategy", UNSET))

        def _parse_fallback_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                fallback_tier_type_0 = CaptainTierEnum(data)

                return fallback_tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        fallback_tier = _parse_fallback_tier(d.pop("FallbackTier", UNSET))

        strict_captain = d.pop("StrictCaptain", UNSET)

        def _parse_prompt_variant(data: object) -> None | PromptVariantEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                prompt_variant_type_0 = PromptVariantEnum(data)

                return prompt_variant_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | PromptVariantEnum | Unset, data)

        prompt_variant = _parse_prompt_variant(d.pop("PromptVariant", UNSET))

        captain_assignment_override_input = cls(
            employee_name=employee_name,
            employee_id=employee_id,
            captain_id=captain_id,
            login_id=login_id,
            runtime=runtime,
            model=model,
            strategy=strategy,
            fallback_tier=fallback_tier,
            strict_captain=strict_captain,
            prompt_variant=prompt_variant,
        )

        captain_assignment_override_input.additional_properties = d
        return captain_assignment_override_input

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
