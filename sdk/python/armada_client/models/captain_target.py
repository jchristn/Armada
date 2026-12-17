from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..models.captain_target_kind_enum import CaptainTargetKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CaptainTarget")

_WIRE_NAMES = camel_names(
    "Kind",
    "Strict",
    "CaptainId",
    "LoginId",
    "Runtime",
    "Model",
    "Strategy",
)


@_attrs_define
class CaptainTarget:
    """
    Attributes:
        kind (CaptainTargetKindEnum):
        strict (bool):
        captain_id (None | str | Unset):
        login_id (None | str | Unset):
        runtime (AgentRuntimeEnum | None | Unset):
        model (None | str | Unset):
        strategy (CaptainSelectionStrategyEnum | None | Unset):
    """

    kind: CaptainTargetKindEnum
    strict: bool
    captain_id: None | str | Unset = UNSET
    login_id: None | str | Unset = UNSET
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    model: None | str | Unset = UNSET
    strategy: CaptainSelectionStrategyEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        strict = self.strict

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Strict": strict,
            }
        )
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

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = CaptainTargetKindEnum(d.pop("Kind"))

        strict = d.pop("Strict")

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

        captain_target = cls(
            kind=kind,
            strict=strict,
            captain_id=captain_id,
            login_id=login_id,
            runtime=runtime,
            model=model,
            strategy=strategy,
        )

        captain_target.additional_properties = d
        return captain_target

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
