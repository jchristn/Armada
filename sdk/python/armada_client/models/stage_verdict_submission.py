from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.stage_evidence import StageEvidence
    from ..models.stage_finding import StageFinding
    from ..models.stage_verification import StageVerification


T = TypeVar("T", bound="StageVerdictSubmission")

_WIRE_NAMES = camel_names(
    "verdict",
    "correctness",
    "blastRadius",
    "sourceFidelity",
    "findings",
    "verifications",
    "evidence",
    "summary",
    "specConflict",
)


@_attrs_define
class StageVerdictSubmission:
    """
    Attributes:
        verdict (str):
        correctness (str):
        blast_radius (str):
        source_fidelity (str):
        findings (list[StageFinding]):
        verifications (list[StageVerification]):
        evidence (StageEvidence):
        summary (None | str | Unset):
        spec_conflict (None | str | Unset):
    """

    verdict: str
    correctness: str
    blast_radius: str
    source_fidelity: str
    findings: list[StageFinding]
    verifications: list[StageVerification]
    evidence: StageEvidence
    summary: None | str | Unset = UNSET
    spec_conflict: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        verdict = self.verdict

        correctness = self.correctness

        blast_radius = self.blast_radius

        source_fidelity = self.source_fidelity

        findings = []
        for findings_item_data in self.findings:
            findings_item = findings_item_data.to_dict()
            findings.append(findings_item)

        verifications = []
        for verifications_item_data in self.verifications:
            verifications_item = verifications_item_data.to_dict()
            verifications.append(verifications_item)

        evidence = self.evidence.to_dict()

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        spec_conflict: None | str | Unset
        if isinstance(self.spec_conflict, Unset):
            spec_conflict = UNSET
        else:
            spec_conflict = self.spec_conflict

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "verdict": verdict,
                "correctness": correctness,
                "blastRadius": blast_radius,
                "sourceFidelity": source_fidelity,
                "findings": findings,
                "verifications": verifications,
                "evidence": evidence,
            }
        )
        if summary is not UNSET:
            field_dict["summary"] = summary
        if spec_conflict is not UNSET:
            field_dict["specConflict"] = spec_conflict

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.stage_evidence import StageEvidence  # noqa: PLC0415
        from ..models.stage_finding import StageFinding  # noqa: PLC0415
        from ..models.stage_verification import StageVerification  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        verdict = d.pop("verdict")

        correctness = d.pop("correctness")

        blast_radius = d.pop("blastRadius")

        source_fidelity = d.pop("sourceFidelity")

        findings = []
        _findings = d.pop("findings")
        for findings_item_data in _findings:
            findings_item = StageFinding.from_dict(findings_item_data)

            findings.append(findings_item)

        verifications = []
        _verifications = d.pop("verifications")
        for verifications_item_data in _verifications:
            verifications_item = StageVerification.from_dict(verifications_item_data)

            verifications.append(verifications_item)

        evidence = StageEvidence.from_dict(d.pop("evidence"))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("summary", UNSET))

        def _parse_spec_conflict(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        spec_conflict = _parse_spec_conflict(d.pop("specConflict", UNSET))

        stage_verdict_submission = cls(
            verdict=verdict,
            correctness=correctness,
            blast_radius=blast_radius,
            source_fidelity=source_fidelity,
            findings=findings,
            verifications=verifications,
            evidence=evidence,
            summary=summary,
            spec_conflict=spec_conflict,
        )

        stage_verdict_submission.additional_properties = d
        return stage_verdict_submission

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
