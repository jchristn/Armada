from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.model_probe_kind_enum import ModelProbeKindEnum
from ..models.model_probe_outcome_enum import ModelProbeOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.model_probe_metrics import ModelProbeMetrics


T = TypeVar("T", bound="ModelProbeResult")

_WIRE_NAMES = camel_names(
    "Id",
    "RunId",
    "Probe",
    "Outcome",
    "Attempts",
    "TokensUsed",
    "DurationMs",
    "Metrics",
    "CreatedUtc",
    "TenantId",
    "Summary",
    "Reason",
    "OutputExcerpt",
)


@_attrs_define
class ModelProbeResult:
    """
    Attributes:
        id (str):
        run_id (str):
        probe (ModelProbeKindEnum):
        outcome (ModelProbeOutcomeEnum):
        attempts (int):
        tokens_used (int):
        duration_ms (int):
        metrics (ModelProbeMetrics):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        summary (None | str | Unset):
        reason (None | str | Unset):
        output_excerpt (None | str | Unset):
    """

    id: str
    run_id: str
    probe: ModelProbeKindEnum
    outcome: ModelProbeOutcomeEnum
    attempts: int
    tokens_used: int
    duration_ms: int
    metrics: ModelProbeMetrics
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    output_excerpt: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        run_id = self.run_id

        probe = self.probe.value

        outcome = self.outcome.value

        attempts = self.attempts

        tokens_used = self.tokens_used

        duration_ms = self.duration_ms

        metrics = self.metrics.to_dict()

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        output_excerpt: None | str | Unset
        if isinstance(self.output_excerpt, Unset):
            output_excerpt = UNSET
        else:
            output_excerpt = self.output_excerpt

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "RunId": run_id,
                "Probe": probe,
                "Outcome": outcome,
                "Attempts": attempts,
                "TokensUsed": tokens_used,
                "DurationMs": duration_ms,
                "Metrics": metrics,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if output_excerpt is not UNSET:
            field_dict["OutputExcerpt"] = output_excerpt

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_probe_metrics import ModelProbeMetrics  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        run_id = d.pop("RunId")

        probe = ModelProbeKindEnum(d.pop("Probe"))

        outcome = ModelProbeOutcomeEnum(d.pop("Outcome"))

        attempts = d.pop("Attempts")

        tokens_used = d.pop("TokensUsed")

        duration_ms = d.pop("DurationMs")

        metrics = ModelProbeMetrics.from_dict(d.pop("Metrics"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_output_excerpt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        output_excerpt = _parse_output_excerpt(d.pop("OutputExcerpt", UNSET))

        model_probe_result = cls(
            id=id,
            run_id=run_id,
            probe=probe,
            outcome=outcome,
            attempts=attempts,
            tokens_used=tokens_used,
            duration_ms=duration_ms,
            metrics=metrics,
            created_utc=created_utc,
            tenant_id=tenant_id,
            summary=summary,
            reason=reason,
            output_excerpt=output_excerpt,
        )

        model_probe_result.additional_properties = d
        return model_probe_result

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
