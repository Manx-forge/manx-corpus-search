/** NewDocList
 * Provides a list of links to the latest and greatest files in the Corpus
 * Which means those document.csv files that git detects as having recent changes
 */
import { use } from "react"
import { Link } from "react-router-dom"

type DocType = {
    name: string
    ident: string
    uploaded: string
    /** speech: several recordings of this collection, in one row */
    collection?: string | null
    count?: number
}

// absolute paths: the list is also rendered away from "/" (/contributions)
const corpora = {
    text: {
        latest: "/api/metadata/latest",
        page: "/docs/",
        contributions: "/contributions",
    },
    speech: {
        latest: "/api/Speech/Latest",
        page: "/speech/",
        contributions: "/speech/contributions",
    },
}
export type Corpus = keyof typeof corpora

const fetchNewDocs = async (url: string): Promise<DocType[]> => {
    const res = await fetch(url)
    if (!res.ok) console.warn(`fetch ${url} returned: ${res.status}`)
    return ((await res.json()) as DocType[] | null) ?? []
}

// each list is fetched once per page load, when it is first shown
const newDocsPromises: Partial<Record<Corpus, Promise<DocType[]>>> = {}
const getNewDocs = (corpus: Corpus) =>
    (newDocsPromises[corpus] ??= fetchNewDocs(corpora[corpus].latest).catch(
        (e: Error) => {
            console.warn(`fetchNewDocs returned:" ${e.message}`)
            return [] as DocType[]
        },
    ))

const formatUploaded = (uploaded: string): string => {
    const date = new Date(uploaded)
    if (isNaN(date.getTime())) return ""
    return date.toLocaleDateString("en-GB", { month: "long", year: "numeric" })
}

/**
 * A row in the list: a link to the document + a muted right-aligned upload date
 * A leading 🎥 emoji in the name denotes video content; keep it, unstyled by the link
 */
const RecentDocRow = ({ doc, page }: { doc: DocType; page: string }) => {
    let name = doc.name
    let emojiPrefix = ""
    if (name.slice(0, 2) == "🎥") {
        name = name.substring(2).trim() // trim the emoji from the name (and any leading spaces)
        emojiPrefix = "🎥 "
    }
    return (
        <div className="recent-doc-row">
            {/* title: desktop clamps long names to one line */}
            {doc.collection ? (
                <a
                    href={`/Browse?corpus=speech&collection=${encodeURIComponent(doc.collection)}`}
                    title={name}
                >
                    {name}
                    {` · ${doc.count?.toLocaleString()} recordings`}
                </a>
            ) : (
                <Link to={page + doc.ident} title={name}>
                    {emojiPrefix}
                    {name}
                </Link>
            )}
            <span className="recent-doc-date">
                {formatUploaded(doc.uploaded)}
            </span>
        </div>
    )
}

export const NewDocList = (props: {
    corpus?: Corpus
    contributionsLink?: boolean
}) => {
    const corpus = props.corpus ?? "text"
    const newDocs = use(getNewDocs(corpus))

    if (!newDocs.length) return <></>
    return (
        <div className="recent-docs">
            <div className="section-label recent-docs-label">
                Recently added
                {/* in the label row, so the link costs no vertical space (#347) */}
                {props.contributionsLink && (
                    <Link
                        className="recent-docs-all"
                        to={corpora[corpus].contributions}
                    >
                        All contributions →
                    </Link>
                )}
            </div>
            <div className="recent-docs-list">
                {newDocs.map((doc) => (
                    <RecentDocRow
                        key={doc.ident}
                        doc={doc}
                        page={corpora[corpus].page}
                    />
                ))}
            </div>
        </div>
    )
}
export default NewDocList
