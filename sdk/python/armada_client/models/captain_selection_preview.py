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
    from ..models.enumeration_result_of_captain_selection_candidate_view import (
        EnumerationResultOfCaptainSelectionCandidateView,
    )


T = TypeVar("T", bound="CaptainSelectionPreview")

_WIRE_NAMES = camel_names(
    "MissionId",
    "IsPreview",
    "Mode",
    "Strategy",
    "AlgorithmVersion",
    "EvaluatedUtc",
    "ReasonCode",
    "CandidateCount",
    "EligibleCount",
    "Candidates",
    "ActualCaptainId",
    "HypotheticalCaptainId",
    "RunnerUpCaptainId",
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
class CaptainSelectionPreview:
    """
    Attributes:
        mission_id (str):
        is_preview (bool):
        mode (UsageSelectionModeEnum):
        strategy (CaptainSelectionStrategyEnum):
        algorithm_version (str):
        evaluated_utc (datetime.datetime):
        reason_code (str):
        candidate_count (int):
        eligible_count (int):
        candidates (EnumerationResultOfCaptainSelectionCandidateView):
        actual_captain_id (None | str | Unset):
        hypothetical_captain_id (None | str | Unset):
        runner_up_captain_id (None | str | Unset):
        target (CaptainTarget | None | Unset):
        target_source (CaptainTargetSourceEnum | None | Unset):
        effective_strategy (CaptainSelectionStrategyEnum | None | Unset):
        strategy_source (CaptainTargetSourceEnum | None | Unset):
        selected_login_id (None | str | Unset):
        selected_band (None | Unset | UsageSelectionBandEnum):
        selected_available_percent (float | None | Unset):
        selected_routing_bucket (None | str | Unset):
    """

    mission_id: str
    is_preview: bool
    mode: UsageSelectionModeEnum
    strategy: CaptainSelectionStrategyEnum
    algorithm_version: str
    evaluated_utc: datetime.datetime
    reason_code: str
    candidate_count: int
    eligible_count: int
    candidates: EnumerationResultOfCaptainSelectionCandidateView
    actual_captain_id: None | str | Unset = UNSET
    hypothetical_captain_id: None | str | Unset = UNSET
    runner_up_captain_id: None | str | Unset = UNSET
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

        mission_id = self.mission_id

        is_preview = self.is_preview

        mode = self.mode.value

        strategy = self.strategy.value

        algorithm_version = self.algorithm_version

        evaluated_utc = utc_text(self.evaluated_utc)

        reason_code = self.reason_code

        candidate_count = self.candidate_count

        eligible_count = self.eligible_count

        candidates = self.candidates.to_dict()

        actual_captain_id: None | str | Unset
        if isinstance(self.actual_captain_id, Unset):
            actual_captain_id = UNSET
        else:
            actual_captain_id = self.actual_captain_id

        hypothetical_captain_id: None | str | Unset
        if isinstance(self.hypothetical_captain_id, Unset):
            hypothetical_captain_id = UNSET
        else:
            hypothetical_captain_id = self.hypothetical_captain_id

        runner_up_captain_id: None | str | Unset
        if isinstance(self.runner_up_captain_id, Unset):
            runner_up_captain_id = UNSET
        else:
            runner_up_captain_id = self.runner_up_captain_id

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
                "MissionId": mission_id,
                "IsPreview": is_preview,
                "Mode": mode,
                "Strategy": strategy,
                "AlgorithmVersion": algorithm_version,
                "EvaluatedUtc": evaluated_utc,
                "ReasonCode": reason_code,
                "CandidateCount": candidate_count,
                "EligibleCount": eligible_count,
                "Candidates": candidates,
            }
        )
        if actual_captain_id is not UNSET:
            field_dict["ActualCaptainId"] = actual_captain_id
        if hypothetical_captain_id is not UNSET:
            field_dict["HypotheticalCaptainId"] = hypothetical_captain_id
        if runner_up_captain_id is not UNSET:
            field_dict["RunnerUpCaptainId"] = runner_up_captain_id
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
        from ..models.enumeration_result_of_captain_selection_candidate_view import (
            EnumerationResultOfCaptainSelectionCandidateView,  # noqa: PLC0415
        )

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        is_preview = d.pop("IsPreview")

        mode = UsageSelectionModeEnum(d.pop("Mode"))

        strategy = CaptainSelectionStrategyEnum(d.pop("Strategy"))

        algorithm_version = d.pop("AlgorithmVersion")

        evaluated_utc = datetime.datetime.fromisoformat(d.pop("EvaluatedUtc"))

        reason_code = d.pop("ReasonCode")

        candidate_count = d.pop("CandidateCount")

        eligible_count = d.pop("EligibleCount")

        candidates = EnumerationResultOfCaptainSelectionCandidateView.from_dict(d.pop("Candidates"))

        def _parse_actual_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        actual_captain_id = _parse_actual_captain_id(d.pop("ActualCaptainId", UNSET))

        def _parse_hypothetical_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        hypothetical_captain_id = _parse_hypothetical_captain_id(d.pop("HypotheticalCaptainId", UNSET))

        def _parse_runner_up_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runner_up_captain_id = _parse_runner_up_captain_id(d.pop("RunnerUpCaptainId", UNSET))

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

        captain_selection_preview = cls(
            mission_id=mission_id,
            is_preview=is_preview,
            mode=mode,
            strategy=strategy,
            algorithm_version=algorithm_version,
            evaluated_utc=evaluated_utc,
            reason_code=reason_code,
            candidate_count=candidate_count,
            eligible_count=eligible_count,
            candidates=candidates,
            actual_captain_id=actual_captain_id,
            hypothetical_captain_id=hypothetical_captain_id,
            runner_up_captain_id=runner_up_captain_id,
            target=target,
            target_source=target_source,
            effective_strategy=effective_strategy,
            strategy_source=strategy_source,
            selected_login_id=selected_login_id,
            selected_band=selected_band,
            selected_available_percent=selected_available_percent,
            selected_routing_bucket=selected_routing_bucket,
        )

        captain_selection_preview.additional_properties = d
        return captain_selection_preview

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
