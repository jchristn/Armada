from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.captain_tier_enum import CaptainTierEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="EmployeeCaptainPriorityInput")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "LoginId",
    "Runtime",
    "Model",
    "Endpoint",
    "MinimumTier",
)


@_attrs_define
class EmployeeCaptainPriorityInput:
    """
    Attributes:
        captain_id (None | str | Unset):
        login_id (None | str | Unset):
        runtime (AgentRuntimeEnum | None | Unset):
        model (None | str | Unset):
        endpoint (None | str | Unset):
        minimum_tier (CaptainTierEnum | None | Unset):
    """

    captain_id: None | str | Unset = UNSET
    login_id: None | str | Unset = UNSET
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    model: None | str | Unset = UNSET
    endpoint: None | str | Unset = UNSET
    minimum_tier: CaptainTierEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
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

        endpoint: None | str | Unset
        if isinstance(self.endpoint, Unset):
            endpoint = UNSET
        else:
            endpoint = self.endpoint

        minimum_tier: None | str | Unset
        if isinstance(self.minimum_tier, Unset):
            minimum_tier = UNSET
        elif isinstance(self.minimum_tier, CaptainTierEnum):
            minimum_tier = self.minimum_tier.value
        else:
            minimum_tier = self.minimum_tier

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if model is not UNSET:
            field_dict["Model"] = model
        if endpoint is not UNSET:
            field_dict["Endpoint"] = endpoint
        if minimum_tier is not UNSET:
            field_dict["MinimumTier"] = minimum_tier

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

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

        def _parse_endpoint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        endpoint = _parse_endpoint(d.pop("Endpoint", UNSET))

        def _parse_minimum_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                minimum_tier_type_0 = CaptainTierEnum(data)

                return minimum_tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        minimum_tier = _parse_minimum_tier(d.pop("MinimumTier", UNSET))

        employee_captain_priority_input = cls(
            captain_id=captain_id,
            login_id=login_id,
            runtime=runtime,
            model=model,
            endpoint=endpoint,
            minimum_tier=minimum_tier,
        )

        employee_captain_priority_input.additional_properties = d
        return employee_captain_priority_input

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
