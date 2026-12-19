from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.stage_disposition import StageDisposition
    from ..models.stage_evidence import StageEvidence
    from ..models.stage_finding import StageFinding
    from ..models.stage_report_section import StageReportSection
    from ..models.stage_verification import StageVerification


T = TypeVar("T", bound="StageResultSubmission")

_WIRE_NAMES = camel_names(
    "status",
    "summary",
    "sections",
    "findings",
    "dispositions",
    "verifications",
    "evidence",
)


@_attrs_define
class StageResultSubmission:
    """
    Attributes:
        status (str):
        summary (str):
        sections (list[StageReportSection]):
        findings (list[StageFinding]):
        dispositions (list[StageDisposition]):
        verifications (list[StageVerification]):
        evidence (StageEvidence):
    """

    status: str
    summary: str
    sections: list[StageReportSection]
    findings: list[StageFinding]
    dispositions: list[StageDisposition]
    verifications: list[StageVerification]
    evidence: StageEvidence
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status

        summary = self.summary

        sections = []
        for sections_item_data in self.sections:
            sections_item = sections_item_data.to_dict()
            sections.append(sections_item)

        findings = []
        for findings_item_data in self.findings:
            findings_item = findings_item_data.to_dict()
            findings.append(findings_item)

        dispositions = []
        for dispositions_item_data in self.dispositions:
            dispositions_item = dispositions_item_data.to_dict()
            dispositions.append(dispositions_item)

        verifications = []
        for verifications_item_data in self.verifications:
            verifications_item = verifications_item_data.to_dict()
            verifications.append(verifications_item)

        evidence = self.evidence.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "status": status,
                "summary": summary,
                "sections": sections,
                "findings": findings,
                "dispositions": dispositions,
                "verifications": verifications,
                "evidence": evidence,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.stage_disposition import StageDisposition  # noqa: PLC0415
        from ..models.stage_evidence import StageEvidence  # noqa: PLC0415
        from ..models.stage_finding import StageFinding  # noqa: PLC0415
        from ..models.stage_report_section import StageReportSection  # noqa: PLC0415
        from ..models.stage_verification import StageVerification  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("status")

        summary = d.pop("summary")

        sections = []
        _sections = d.pop("sections")
        for sections_item_data in _sections:
            sections_item = StageReportSection.from_dict(sections_item_data)

            sections.append(sections_item)

        findings = []
        _findings = d.pop("findings")
        for findings_item_data in _findings:
            findings_item = StageFinding.from_dict(findings_item_data)

            findings.append(findings_item)

        dispositions = []
        _dispositions = d.pop("dispositions")
        for dispositions_item_data in _dispositions:
            dispositions_item = StageDisposition.from_dict(dispositions_item_data)

            dispositions.append(dispositions_item)

        verifications = []
        _verifications = d.pop("verifications")
        for verifications_item_data in _verifications:
            verifications_item = StageVerification.from_dict(verifications_item_data)

            verifications.append(verifications_item)

        evidence = StageEvidence.from_dict(d.pop("evidence"))

        stage_result_submission = cls(
            status=status,
            summary=summary,
            sections=sections,
            findings=findings,
            dispositions=dispositions,
            verifications=verifications,
            evidence=evidence,
        )

        stage_result_submission.additional_properties = d
        return stage_result_submission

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
