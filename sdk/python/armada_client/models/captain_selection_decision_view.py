from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..models.captain_target_source_enum import CaptainTargetSourceEnum
from ..models.usage_selection_band_enum import UsageSelectionBandEnum
from ..models.usage_selection_mode_enum import UsageSelectionModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.captain_target import CaptainTarget


T = TypeVar("T", bound="CaptainSelectionDecisionView")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "MissionId",
    "Trigger",
    "Outcome",
    "Mode",
    "Strategy",
    "SelectedCaptainAvailable",
    "ReasonCode",
    "AlgorithmVersion",
    "PolicyRevisionId",
    "EvaluatedUtc",
    "ExecutionAttemptId",
    "SelectedCaptainId",
    "SelectedCaptainName",
    "IntendedModel",
    "ReportedModel",
    "ModelReportingSource",
    "HypotheticalCaptainId",
    "NextReconsiderUtc",
    "Target",
    "TargetSource",
    "EffectiveStrategy",
    "StrategySource",
    "SelectedLoginId",
    "SelectedBand",
    "SelectedAvailablePercent",
    "SelectedRoutingBucket",
)


@_attrs_define
class CaptainSelectionDecisionView:
    """
    Attributes:
        id (str):
        tenant_id (str):
        mission_id (str):
        trigger (str):
        outcome (str):
        mode (UsageSelectionModeEnum):
        strategy (CaptainSelectionStrategyEnum):
        selected_captain_available (bool):
        reason_code (str):
        algorithm_version (str):
        policy_revision_id (str):
        evaluated_utc (datetime.datetime):
        execution_attempt_id (None | str | Unset):
        selected_captain_id (None | str | Unset):
        selected_captain_name (None | str | Unset):
        intended_model (None | str | Unset):
        reported_model (None | str | Unset):
        model_reporting_source (None | str | Unset):
        hypothetical_captain_id (None | str | Unset):
        next_reconsider_utc (datetime.datetime | None | Unset):
        target (CaptainTarget | None | Unset):
        target_source (CaptainTargetSourceEnum | None | Unset):
        effective_strategy (CaptainSelectionStrategyEnum | None | Unset):
        strategy_source (CaptainTargetSourceEnum | None | Unset):
        selected_login_id (None | str | Unset):
        selected_band (None | Unset | UsageSelectionBandEnum):
        selected_available_percent (float | None | Unset):
        selected_routing_bucket (None | str | Unset):
    """

    id: str
    tenant_id: str
    mission_id: str
    trigger: str
    outcome: str
    mode: UsageSelectionModeEnum
    strategy: CaptainSelectionStrategyEnum
    selected_captain_available: bool
    reason_code: str
    algorithm_version: str
    policy_revision_id: str
    evaluated_utc: datetime.datetime
    execution_attempt_id: None | str | Unset = UNSET
    selected_captain_id: None | str | Unset = UNSET
    selected_captain_name: None | str | Unset = UNSET
    intended_model: None | str | Unset = UNSET
    reported_model: None | str | Unset = UNSET
    model_reporting_source: None | str | Unset = UNSET
    hypothetical_captain_id: None | str | Unset = UNSET
    next_reconsider_utc: datetime.datetime | None | Unset = UNSET
    target: CaptainTarget | None | Unset = UNSET
    target_source: CaptainTargetSourceEnum | None | Unset = UNSET
    effective_strategy: CaptainSelectionStrategyEnum | None | Unset = UNSET
    strategy_source: CaptainTargetSourceEnum | None | Unset = UNSET
    selected_login_id: None | str | Unset = UNSET
    selected_band: None | Unset | UsageSelectionBandEnum = UNSET
    selected_available_percent: float | None | Unset = UNSET
    selected_routing_bucket: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415

        id = self.id

        tenant_id = self.tenant_id

        mission_id = self.mission_id

        trigger = self.trigger

        outcome = self.outcome

        mode = self.mode.value

        strategy = self.strategy.value

        selected_captain_available = self.selected_captain_available

        reason_code = self.reason_code

        algorithm_version = self.algorithm_version

        policy_revision_id = self.policy_revision_id

        evaluated_utc = utc_text(self.evaluated_utc)

        execution_attempt_id: None | str | Unset
        if isinstance(self.execution_attempt_id, Unset):
            execution_attempt_id = UNSET
        else:
            execution_attempt_id = self.execution_attempt_id

        selected_captain_id: None | str | Unset
        if isinstance(self.selected_captain_id, Unset):
            selected_captain_id = UNSET
        else:
            selected_captain_id = self.selected_captain_id

        selected_captain_name: None | str | Unset
        if isinstance(self.selected_captain_name, Unset):
            selected_captain_name = UNSET
        else:
            selected_captain_name = self.selected_captain_name

        intended_model: None | str | Unset
        if isinstance(self.intended_model, Unset):
            intended_model = UNSET
        else:
            intended_model = self.intended_model

        reported_model: None | str | Unset
        if isinstance(self.reported_model, Unset):
            reported_model = UNSET
        else:
            reported_model = self.reported_model

        model_reporting_source: None | str | Unset
        if isinstance(self.model_reporting_source, Unset):
            model_reporting_source = UNSET
        else:
            model_reporting_source = self.model_reporting_source

        hypothetical_captain_id: None | str | Unset
        if isinstance(self.hypothetical_captain_id, Unset):
            hypothetical_captain_id = UNSET
        else:
            hypothetical_captain_id = self.hypothetical_captain_id

        next_reconsider_utc: None | str | Unset
        if isinstance(self.next_reconsider_utc, Unset):
            next_reconsider_utc = UNSET
        elif isinstance(self.next_reconsider_utc, datetime.datetime):
            next_reconsider_utc = utc_text(self.next_reconsider_utc)
        else:
            next_reconsider_utc = self.next_reconsider_utc

        target: dict[str, Any] | None | Unset
        if isinstance(self.target, Unset):
            target = UNSET
        elif isinstance(self.target, CaptainTarget):
            target = self.target.to_dict()
        else:
            target = self.target

        target_source: None | str | Unset
        if isinstance(self.target_source, Unset):
            target_source = UNSET
        elif isinstance(self.target_source, CaptainTargetSourceEnum):
            target_source = self.target_source.value
        else:
            target_source = self.target_source

        effective_strategy: None | str | Unset
        if isinstance(self.effective_strategy, Unset):
            effective_strategy = UNSET
        elif isinstance(self.effective_strategy, CaptainSelectionStrategyEnum):
            effective_strategy = self.effective_strategy.value
        else:
            effective_strategy = self.effective_strategy

        strategy_source: None | str | Unset
        if isinstance(self.strategy_source, Unset):
            strategy_source = UNSET
        elif isinstance(self.strategy_source, CaptainTargetSourceEnum):
            strategy_source = self.strategy_source.value
        else:
            strategy_source = self.strategy_source

        selected_login_id: None | str | Unset
        if isinstance(self.selected_login_id, Unset):
            selected_login_id = UNSET
        else:
            selected_login_id = self.selected_login_id

        selected_band: None | str | Unset
        if isinstance(self.selected_band, Unset):
            selected_band = UNSET
        elif isinstance(self.selected_band, UsageSelectionBandEnum):
            selected_band = self.selected_band.value
        else:
            selected_band = self.selected_band

        selected_available_percent: float | None | Unset
        if isinstance(self.selected_available_percent, Unset):
            selected_available_percent = UNSET
        else:
            selected_available_percent = self.selected_available_percent

        selected_routing_bucket: None | str | Unset
        if isinstance(self.selected_routing_bucket, Unset):
            selected_routing_bucket = UNSET
        else:
            selected_routing_bucket = self.selected_routing_bucket

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "MissionId": mission_id,
                "Trigger": trigger,
                "Outcome": outcome,
                "Mode": mode,
                "Strategy": strategy,
                "SelectedCaptainAvailable": selected_captain_available,
                "ReasonCode": reason_code,
                "AlgorithmVersion": algorithm_version,
                "PolicyRevisionId": policy_revision_id,
                "EvaluatedUtc": evaluated_utc,
            }
        )
        if execution_attempt_id is not UNSET:
            field_dict["ExecutionAttemptId"] = execution_attempt_id
        if selected_captain_id is not UNSET:
            field_dict["SelectedCaptainId"] = selected_captain_id
        if selected_captain_name is not UNSET:
            field_dict["SelectedCaptainName"] = selected_captain_name
        if intended_model is not UNSET:
            field_dict["IntendedModel"] = intended_model
        if reported_model is not UNSET:
            field_dict["ReportedModel"] = reported_model
        if model_reporting_source is not UNSET:
            field_dict["ModelReportingSource"] = model_reporting_source
        if hypothetical_captain_id is not UNSET:
            field_dict["HypotheticalCaptainId"] = hypothetical_captain_id
        if next_reconsider_utc is not UNSET:
            field_dict["NextReconsiderUtc"] = next_reconsider_utc
        if target is not UNSET:
            field_dict["Target"] = target
        if target_source is not UNSET:
            field_dict["TargetSource"] = target_source
        if effective_strategy is not UNSET:
            field_dict["EffectiveStrategy"] = effective_strategy
        if strategy_source is not UNSET:
            field_dict["StrategySource"] = strategy_source
        if selected_login_id is not UNSET:
            field_dict["SelectedLoginId"] = selected_login_id
        if selected_band is not UNSET:
            field_dict["SelectedBand"] = selected_band
        if selected_available_percent is not UNSET:
            field_dict["SelectedAvailablePercent"] = selected_available_percent
        if selected_routing_bucket is not UNSET:
            field_dict["SelectedRoutingBucket"] = selected_routing_bucket

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        mission_id = d.pop("MissionId")

        trigger = d.pop("Trigger")

        outcome = d.pop("Outcome")

        mode = UsageSelectionModeEnum(d.pop("Mode"))

        strategy = CaptainSelectionStrategyEnum(d.pop("Strategy"))

        selected_captain_available = d.pop("SelectedCaptainAvailable")

        reason_code = d.pop("ReasonCode")

        algorithm_version = d.pop("AlgorithmVersion")

        policy_revision_id = d.pop("PolicyRevisionId")

        evaluated_utc = datetime.datetime.fromisoformat(d.pop("EvaluatedUtc"))

        def _parse_execution_attempt_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        execution_attempt_id = _parse_execution_attempt_id(d.pop("ExecutionAttemptId", UNSET))

        def _parse_selected_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        selected_captain_id = _parse_selected_captain_id(d.pop("SelectedCaptainId", UNSET))

        def _parse_selected_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        selected_captain_name = _parse_selected_captain_name(d.pop("SelectedCaptainName", UNSET))

        def _parse_intended_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        intended_model = _parse_intended_model(d.pop("IntendedModel", UNSET))

        def _parse_reported_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reported_model = _parse_reported_model(d.pop("ReportedModel", UNSET))

        def _parse_model_reporting_source(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_reporting_source = _parse_model_reporting_source(d.pop("ModelReportingSource", UNSET))

        def _parse_hypothetical_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        hypothetical_captain_id = _parse_hypothetical_captain_id(d.pop("HypotheticalCaptainId", UNSET))

        def _parse_next_reconsider_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                next_reconsider_utc_type_0 = datetime.datetime.fromisoformat(data)

                return next_reconsider_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        next_reconsider_utc = _parse_next_reconsider_utc(d.pop("NextReconsiderUtc", UNSET))

        def _parse_target(data: object) -> CaptainTarget | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                target_type_0 = CaptainTarget.from_dict(data)

                return target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTarget | None | Unset, data)

        target = _parse_target(d.pop("Target", UNSET))

        def _parse_target_source(data: object) -> CaptainTargetSourceEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                target_source_type_0 = CaptainTargetSourceEnum(data)

                return target_source_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetSourceEnum | None | Unset, data)

        target_source = _parse_target_source(d.pop("TargetSource", UNSET))

        def _parse_effective_strategy(data: object) -> CaptainSelectionStrategyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                effective_strategy_type_0 = CaptainSelectionStrategyEnum(data)

                return effective_strategy_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainSelectionStrategyEnum | None | Unset, data)

        effective_strategy = _parse_effective_strategy(d.pop("EffectiveStrategy", UNSET))

        def _parse_strategy_source(data: object) -> CaptainTargetSourceEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                strategy_source_type_0 = CaptainTargetSourceEnum(data)

                return strategy_source_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetSourceEnum | None | Unset, data)

        strategy_source = _parse_strategy_source(d.pop("StrategySource", UNSET))

        def _parse_selected_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        selected_login_id = _parse_selected_login_id(d.pop("SelectedLoginId", UNSET))

        def _parse_selected_band(data: object) -> None | Unset | UsageSelectionBandEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                selected_band_type_0 = UsageSelectionBandEnum(data)

                return selected_band_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageSelectionBandEnum, data)

        selected_band = _parse_selected_band(d.pop("SelectedBand", UNSET))

        def _parse_selected_available_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        selected_available_percent = _parse_selected_available_percent(d.pop("SelectedAvailablePercent", UNSET))

        def _parse_selected_routing_bucket(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        selected_routing_bucket = _parse_selected_routing_bucket(d.pop("SelectedRoutingBucket", UNSET))

        captain_selection_decision_view = cls(
            id=id,
            tenant_id=tenant_id,
            mission_id=mission_id,
            trigger=trigger,
            outcome=outcome,
            mode=mode,
            strategy=strategy,
            selected_captain_available=selected_captain_available,
            reason_code=reason_code,
            algorithm_version=algorithm_version,
            policy_revision_id=policy_revision_id,
            evaluated_utc=evaluated_utc,
            execution_attempt_id=execution_attempt_id,
            selected_captain_id=selected_captain_id,
            selected_captain_name=selected_captain_name,
            intended_model=intended_model,
            reported_model=reported_model,
            model_reporting_source=model_reporting_source,
            hypothetical_captain_id=hypothetical_captain_id,
            next_reconsider_utc=next_reconsider_utc,
            target=target,
            target_source=target_source,
            effective_strategy=effective_strategy,
            strategy_source=strategy_source,
            selected_login_id=selected_login_id,
            selected_band=selected_band,
            selected_available_percent=selected_available_percent,
            selected_routing_bucket=selected_routing_bucket,
        )

        captain_selection_decision_view.additional_properties = d
        return captain_selection_decision_view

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
