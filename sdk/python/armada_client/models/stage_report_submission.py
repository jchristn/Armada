from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.stage_report_source import StageReportSource


T = TypeVar("T", bound="StageReportSubmission")

_WIRE_NAMES = camel_names(
    "summary",
    "sources",
    "confidence",
    "body",
    "bodyArtifactId",
    "confidenceReason",
)


@_attrs_define
class StageReportSubmission:
    """
    Attributes:
        summary (str):
        sources (list[StageReportSource]):
        confidence (str):
        body (None | str | Unset):
        body_artifact_id (None | str | Unset):
        confidence_reason (None | str | Unset):
    """

    summary: str
    sources: list[StageReportSource]
    confidence: str
    body: None | str | Unset = UNSET
    body_artifact_id: None | str | Unset = UNSET
    confidence_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        summary = self.summary

        sources = []
        for sources_item_data in self.sources:
            sources_item = sources_item_data.to_dict()
            sources.append(sources_item)

        confidence = self.confidence

        body: None | str | Unset
        if isinstance(self.body, Unset):
            body = UNSET
        else:
            body = self.body

        body_artifact_id: None | str | Unset
        if isinstance(self.body_artifact_id, Unset):
            body_artifact_id = UNSET
        else:
            body_artifact_id = self.body_artifact_id

        confidence_reason: None | str | Unset
        if isinstance(self.confidence_reason, Unset):
            confidence_reason = UNSET
        else:
            confidence_reason = self.confidence_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "summary": summary,
                "sources": sources,
                "confidence": confidence,
            }
        )
        if body is not UNSET:
            field_dict["body"] = body
        if body_artifact_id is not UNSET:
            field_dict["bodyArtifactId"] = body_artifact_id
        if confidence_reason is not UNSET:
            field_dict["confidenceReason"] = confidence_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.stage_report_source import StageReportSource  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        summary = d.pop("summary")

        sources = []
        _sources = d.pop("sources")
        for sources_item_data in _sources:
            sources_item = StageReportSource.from_dict(sources_item_data)

            sources.append(sources_item)

        confidence = d.pop("confidence")

        def _parse_body(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        body = _parse_body(d.pop("body", UNSET))

        def _parse_body_artifact_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        body_artifact_id = _parse_body_artifact_id(d.pop("bodyArtifactId", UNSET))

        def _parse_confidence_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        confidence_reason = _parse_confidence_reason(d.pop("confidenceReason", UNSET))

        stage_report_submission = cls(
            summary=summary,
            sources=sources,
            confidence=confidence,
            body=body,
            body_artifact_id=body_artifact_id,
            confidence_reason=confidence_reason,
        )

        stage_report_submission.additional_properties = d
        return stage_report_submission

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
