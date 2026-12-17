from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_config_recommendation import BlackBoxConfigRecommendation
    from ..models.black_box_finding import BlackBoxFinding
    from ..models.black_box_improvement import BlackBoxImprovement
    from ..models.black_box_recovery_path import BlackBoxRecoveryPath
    from ..models.black_box_resilience import BlackBoxResilience
    from ..models.black_box_triage_verdict import BlackBoxTriageVerdict


T = TypeVar("T", bound="BlackBoxAnalysis")

_WIRE_NAMES = camel_names(
    "SummaryIsModelWritten",
    "Why",
    "ConfigRecommendations",
    "ArmadaImprovements",
    "RecoveryPaths",
    "Summary",
    "Triage",
    "Resilience",
)


@_attrs_define
class BlackBoxAnalysis:
    """
    Attributes:
        summary_is_model_written (bool):
        why (list[BlackBoxFinding]):
        config_recommendations (list[BlackBoxConfigRecommendation]):
        armada_improvements (list[BlackBoxImprovement]):
        recovery_paths (list[BlackBoxRecoveryPath]):
        summary (None | str | Unset):
        triage (BlackBoxTriageVerdict | None | Unset):
        resilience (BlackBoxResilience | None | Unset):
    """

    summary_is_model_written: bool
    why: list[BlackBoxFinding]
    config_recommendations: list[BlackBoxConfigRecommendation]
    armada_improvements: list[BlackBoxImprovement]
    recovery_paths: list[BlackBoxRecoveryPath]
    summary: None | str | Unset = UNSET
    triage: BlackBoxTriageVerdict | None | Unset = UNSET
    resilience: BlackBoxResilience | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_resilience import BlackBoxResilience  # noqa: PLC0415
        from ..models.black_box_triage_verdict import BlackBoxTriageVerdict  # noqa: PLC0415

        summary_is_model_written = self.summary_is_model_written

        why = []
        for why_item_data in self.why:
            why_item = why_item_data.to_dict()
            why.append(why_item)

        config_recommendations = []
        for config_recommendations_item_data in self.config_recommendations:
            config_recommendations_item = config_recommendations_item_data.to_dict()
            config_recommendations.append(config_recommendations_item)

        armada_improvements = []
        for armada_improvements_item_data in self.armada_improvements:
            armada_improvements_item = armada_improvements_item_data.to_dict()
            armada_improvements.append(armada_improvements_item)

        recovery_paths = []
        for recovery_paths_item_data in self.recovery_paths:
            recovery_paths_item = recovery_paths_item_data.to_dict()
            recovery_paths.append(recovery_paths_item)

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        triage: dict[str, Any] | None | Unset
        if isinstance(self.triage, Unset):
            triage = UNSET
        elif isinstance(self.triage, BlackBoxTriageVerdict):
            triage = self.triage.to_dict()
        else:
            triage = self.triage

        resilience: dict[str, Any] | None | Unset
        if isinstance(self.resilience, Unset):
            resilience = UNSET
        elif isinstance(self.resilience, BlackBoxResilience):
            resilience = self.resilience.to_dict()
        else:
            resilience = self.resilience

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SummaryIsModelWritten": summary_is_model_written,
                "Why": why,
                "ConfigRecommendations": config_recommendations,
                "ArmadaImprovements": armada_improvements,
                "RecoveryPaths": recovery_paths,
            }
        )
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if triage is not UNSET:
            field_dict["Triage"] = triage
        if resilience is not UNSET:
            field_dict["Resilience"] = resilience

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_config_recommendation import BlackBoxConfigRecommendation  # noqa: PLC0415
        from ..models.black_box_finding import BlackBoxFinding  # noqa: PLC0415
        from ..models.black_box_improvement import BlackBoxImprovement  # noqa: PLC0415
        from ..models.black_box_recovery_path import BlackBoxRecoveryPath  # noqa: PLC0415
        from ..models.black_box_resilience import BlackBoxResilience  # noqa: PLC0415
        from ..models.black_box_triage_verdict import BlackBoxTriageVerdict  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        summary_is_model_written = d.pop("SummaryIsModelWritten")

        why = []
        _why = d.pop("Why")
        for why_item_data in _why:
            why_item = BlackBoxFinding.from_dict(why_item_data)

            why.append(why_item)

        config_recommendations = []
        _config_recommendations = d.pop("ConfigRecommendations")
        for config_recommendations_item_data in _config_recommendations:
            config_recommendations_item = BlackBoxConfigRecommendation.from_dict(config_recommendations_item_data)

            config_recommendations.append(config_recommendations_item)

        armada_improvements = []
        _armada_improvements = d.pop("ArmadaImprovements")
        for armada_improvements_item_data in _armada_improvements:
            armada_improvements_item = BlackBoxImprovement.from_dict(armada_improvements_item_data)

            armada_improvements.append(armada_improvements_item)

        recovery_paths = []
        _recovery_paths = d.pop("RecoveryPaths")
        for recovery_paths_item_data in _recovery_paths:
            recovery_paths_item = BlackBoxRecoveryPath.from_dict(recovery_paths_item_data)

            recovery_paths.append(recovery_paths_item)

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_triage(data: object) -> BlackBoxTriageVerdict | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                triage_type_0 = BlackBoxTriageVerdict.from_dict(data)

                return triage_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxTriageVerdict | None | Unset, data)

        triage = _parse_triage(d.pop("Triage", UNSET))

        def _parse_resilience(data: object) -> BlackBoxResilience | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                resilience_type_0 = BlackBoxResilience.from_dict(data)

                return resilience_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxResilience | None | Unset, data)

        resilience = _parse_resilience(d.pop("Resilience", UNSET))

        black_box_analysis = cls(
            summary_is_model_written=summary_is_model_written,
            why=why,
            config_recommendations=config_recommendations,
            armada_improvements=armada_improvements,
            recovery_paths=recovery_paths,
            summary=summary,
            triage=triage,
            resilience=resilience,
        )

        black_box_analysis.additional_properties = d
        return black_box_analysis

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
