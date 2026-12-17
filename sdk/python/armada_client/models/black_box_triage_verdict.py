from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_confidence_enum import BlackBoxConfidenceEnum
from ..models.black_box_triage_enum import BlackBoxTriageEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_triage_vote import BlackBoxTriageVote


T = TypeVar("T", bound="BlackBoxTriageVerdict")

_WIRE_NAMES = camel_names(
    "Verdict",
    "Confidence",
    "Votes",
    "TiedWith",
    "PriorApplied",
    "Suspected",
)


@_attrs_define
class BlackBoxTriageVerdict:
    """
    Attributes:
        verdict (BlackBoxTriageEnum):
        confidence (BlackBoxConfidenceEnum):
        votes (list[BlackBoxTriageVote]):
        tied_with (list[BlackBoxTriageEnum]):
        prior_applied (bool):
        suspected (bool):
    """

    verdict: BlackBoxTriageEnum
    confidence: BlackBoxConfidenceEnum
    votes: list[BlackBoxTriageVote]
    tied_with: list[BlackBoxTriageEnum]
    prior_applied: bool
    suspected: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        verdict = self.verdict.value

        confidence = self.confidence.value

        votes = []
        for votes_item_data in self.votes:
            votes_item = votes_item_data.to_dict()
            votes.append(votes_item)

        tied_with = []
        for tied_with_item_data in self.tied_with:
            tied_with_item = tied_with_item_data.value
            tied_with.append(tied_with_item)

        prior_applied = self.prior_applied

        suspected = self.suspected

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Verdict": verdict,
                "Confidence": confidence,
                "Votes": votes,
                "TiedWith": tied_with,
                "PriorApplied": prior_applied,
                "Suspected": suspected,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_triage_vote import BlackBoxTriageVote  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        verdict = BlackBoxTriageEnum(d.pop("Verdict"))

        confidence = BlackBoxConfidenceEnum(d.pop("Confidence"))

        votes = []
        _votes = d.pop("Votes")
        for votes_item_data in _votes:
            votes_item = BlackBoxTriageVote.from_dict(votes_item_data)

            votes.append(votes_item)

        tied_with = []
        _tied_with = d.pop("TiedWith")
        for tied_with_item_data in _tied_with:
            tied_with_item = BlackBoxTriageEnum(tied_with_item_data)

            tied_with.append(tied_with_item)

        prior_applied = d.pop("PriorApplied")

        suspected = d.pop("Suspected")

        black_box_triage_verdict = cls(
            verdict=verdict,
            confidence=confidence,
            votes=votes,
            tied_with=tied_with,
            prior_applied=prior_applied,
            suspected=suspected,
        )

        black_box_triage_verdict.additional_properties = d
        return black_box_triage_verdict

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
