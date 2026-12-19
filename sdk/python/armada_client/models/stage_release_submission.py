from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.stage_release_artifact import StageReleaseArtifact


T = TypeVar("T", bound="StageReleaseSubmission")

_WIRE_NAMES = camel_names(
    "version",
    "artifacts",
    "evidence",
    "summary",
    "versionReason",
    "tag",
    "notes",
)


@_attrs_define
class StageReleaseSubmission:
    """
    Attributes:
        version (str):
        artifacts (list[StageReleaseArtifact]):
        evidence (list[str]):
        summary (str):
        version_reason (None | str | Unset):
        tag (None | str | Unset):
        notes (None | str | Unset):
    """

    version: str
    artifacts: list[StageReleaseArtifact]
    evidence: list[str]
    summary: str
    version_reason: None | str | Unset = UNSET
    tag: None | str | Unset = UNSET
    notes: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        version = self.version

        artifacts = []
        for artifacts_item_data in self.artifacts:
            artifacts_item = artifacts_item_data.to_dict()
            artifacts.append(artifacts_item)

        evidence = self.evidence

        summary = self.summary

        version_reason: None | str | Unset
        if isinstance(self.version_reason, Unset):
            version_reason = UNSET
        else:
            version_reason = self.version_reason

        tag: None | str | Unset
        if isinstance(self.tag, Unset):
            tag = UNSET
        else:
            tag = self.tag

        notes: None | str | Unset
        if isinstance(self.notes, Unset):
            notes = UNSET
        else:
            notes = self.notes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "version": version,
                "artifacts": artifacts,
                "evidence": evidence,
                "summary": summary,
            }
        )
        if version_reason is not UNSET:
            field_dict["versionReason"] = version_reason
        if tag is not UNSET:
            field_dict["tag"] = tag
        if notes is not UNSET:
            field_dict["notes"] = notes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.stage_release_artifact import StageReleaseArtifact  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        version = d.pop("version")

        artifacts = []
        _artifacts = d.pop("artifacts")
        for artifacts_item_data in _artifacts:
            artifacts_item = StageReleaseArtifact.from_dict(artifacts_item_data)

            artifacts.append(artifacts_item)

        evidence = cast(list[str], d.pop("evidence"))

        summary = d.pop("summary")

        def _parse_version_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        version_reason = _parse_version_reason(d.pop("versionReason", UNSET))

        def _parse_tag(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tag = _parse_tag(d.pop("tag", UNSET))

        def _parse_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        notes = _parse_notes(d.pop("notes", UNSET))

        stage_release_submission = cls(
            version=version,
            artifacts=artifacts,
            evidence=evidence,
            summary=summary,
            version_reason=version_reason,
            tag=tag,
            notes=notes,
        )

        stage_release_submission.additional_properties = d
        return stage_release_submission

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
